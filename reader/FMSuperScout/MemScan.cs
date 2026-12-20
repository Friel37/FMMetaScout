using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace FMSuperScout;

internal sealed class MemScan : IDisposable
{
	private struct MEMORYSTATUSEX
	{
		public uint dwLength;

		public uint dwMemoryLoad;

		public ulong ullTotalPhys;

		public ulong ullAvailPhys;

		public ulong ullTotalPageFile;

		public ulong ullAvailPageFile;

		public ulong ullTotalVirtual;

		public ulong ullAvailVirtual;

		public ulong ullAvailExtendedVirtual;
	}

	private nint handle;

	private Func<ulong, int, byte[]> fixture;

	public List<(ulong start, ulong size)> ScanRegions = new List<(ulong, ulong)>();

	// ---- pagina-cache voor kleine veldlezingen ----
	// Vrijwel alle leestijd zat in losse ReadProcessMemory-calls per veld: U8/U16/U32/Ptr
	// deden er elk één, en ReadPlayer leest ~55 attributen + ~20 velden per speler. Al die
	// velden liggen binnen ~0x2A0 bytes van de persoon, dus één 4 KB-pagina lezen en de
	// velden daaruit serveren vervangt ~70 syscalls per speler door 1. Direct-mapped per
	// thread (64 vensters = 256 KB) zodat ook veelgelezen objecten (vtables, landen, clubs)
	// in de cache blijven. ReadProcessMemory op een gedeelde handle is thread-safe.
	private const int WIN_SHIFT = 12;

	private const int WIN_SIZE = 1 << WIN_SHIFT;

	private const int WIN_SLOTS = 512;

	[ThreadStatic]
	private static byte[][] winBuf;

	[ThreadStatic]
	private static ulong[] winTag;

	[ThreadStatic]
	private static byte[] tlsBuf;

	private static byte[] Tls => tlsBuf ?? (tlsBuf = new byte[16]);

	// Leesprofiel (voor reader.log/diagnostics): hoeveel pagina's er echt gelezen zijn, hoeveel
	// rechtstreekse lezingen en hoeveel tijd er in ReadProcessMemory zat.
	internal static long StatPageReads;

	internal static long StatDirectReads;

	internal static long StatRawTicks;

	// Pointer-caches: FM hergebruikt naam-, land-, club- en competitieobjecten sterk (in de
	// praktijk ~940k naam-lezingen voor 189k objecten en ~1,1M tekst-lezingen voor 31k
	// objecten). Het resultaat per object bewaren scheelt zowel syscalls als string-
	// allocaties. Geldig binnen één scan (één MemScan-instantie per dump); alle aanroepers
	// gebruiken dezelfde maxLen (128).
	private readonly Dictionary<ulong, string> nestedCache = new Dictionary<ulong, string>();

	private readonly Dictionary<ulong, string> indirectCache = new Dictionary<ulong, string>();

	private readonly Dictionary<ulong, string> cstrCache = new Dictionary<ulong, string>();

	[ThreadStatic]
	private static byte[] strBuf;

	internal static string ReadProfile()
	{
		long rawMs = StatRawTicks * 1000 / Stopwatch.Frequency;
		return $"Leesprofiel: {StatPageReads:N0} pagina-lezingen (4 KB) · {StatDirectReads:N0} rechtstreeks · {rawMs:N0} ms in ReadProcessMemory · gc {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)} · {GC.GetTotalAllocatedBytes(false) / 1048576:N0} MB gealloceerd";
	}

	public ulong GaBase { get; private set; }

	public ulong GaEnd { get; private set; }

	public ulong GpBase { get; private set; }

	public ulong GpEnd { get; private set; }

	public string GpPath { get; private set; }

	public string ImageNote => null;

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern nint OpenProcess(uint access, bool inherit, int pid);

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool ReadProcessMemory(nint h, ulong address, byte[] buffer, nuint size, out nuint read);

	[DllImport("kernel32.dll")]
	private static extern bool CloseHandle(nint h);

	internal MemScan(Func<ulong, int, byte[]> fixtureRead)
	{
		fixture = fixtureRead;
	}

	public MemScan(bool unused = false)
	{
		using Process process = Process.GetProcessById(ReaderHost.ProcessId);
		handle = OpenProcess(1040u, inherit: false, process.Id);
		if (handle == 0)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error());
		}
		try
		{
			foreach (ProcessModule module in process.Modules)
			{
				ulong num = (ulong)((IntPtr)module.BaseAddress).ToInt64();
				ulong num2 = num + (ulong)module.ModuleMemorySize;
				if (module.ModuleName.Equals("game_plugin.dll", StringComparison.OrdinalIgnoreCase))
				{
					GpBase = num;
					GpEnd = num2;
					GpPath = module.FileName;
				}
				if (module.ModuleName.Equals("GameAssembly.dll", StringComparison.OrdinalIgnoreCase))
				{
					GaBase = num;
					GaEnd = num2;
				}
			}
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	public void Dispose()
	{
		if (handle != 0)
		{
			CloseHandle(handle);
			handle = 0;
		}
	}

	public bool ReadBlock(ulong a, byte[] b, int n)
	{
		if (a < 65536 || n < 0 || n > b.Length || a > (ulong)(140737488355327L - n))
		{
			return false;
		}
		if (fixture != null)
		{
			byte[] array = fixture(a, n);
			if (array == null || array.Length != n)
			{
				return false;
			}
			Buffer.BlockCopy(array, 0, b, 0, n);
			return true;
		}
		// Kleine lezingen (U8/U16/U32/Ptr, korte strings) uit de pagina-cache; grote blokken
		// (ArrayAt, lange strings) rechtstreeks.
		if (n > 0 && n <= WIN_SIZE / 2)
		{
			ulong baseAddr = a & ~(ulong)(WIN_SIZE - 1);
			ulong offset = a - baseAddr;
			if (offset + (ulong)n <= (ulong)WIN_SIZE && PageWindow(baseAddr, out byte[] window))
			{
				Buffer.BlockCopy(window, (int)offset, b, 0, n);
				return true;
			}
		}
		Interlocked.Increment(ref StatDirectReads);
		return RawRead(a, b, n);
	}

	private bool RawRead(ulong a, byte[] b, int n)
	{
		long t0 = Stopwatch.GetTimestamp();
		bool ok = ReadProcessMemory(handle, a, b, (nuint)n, out var read);
		Interlocked.Add(ref StatRawTicks, Stopwatch.GetTimestamp() - t0);
		if (ok)
		{
			return read == (nuint)n;
		}
		return false;
	}

	// Levert de pagina (4 KB, page-aligned) die baseAddr bevat; leest hem één keer in.
	// Faalt alleen als de pagina niet (volledig) leesbaar is; de aanroeper valt dan terug
	// op een exacte lezing van alleen het gevraagde veld.
	private bool PageWindow(ulong baseAddr, out byte[] window)
	{
		if (winBuf == null)
		{
			winBuf = new byte[WIN_SLOTS][];
			winTag = new ulong[WIN_SLOTS];
		}
		int slot = (int)((baseAddr >> WIN_SHIFT) % (ulong)WIN_SLOTS);
		if (winTag[slot] == baseAddr)
		{
			window = winBuf[slot];
			return true;
		}
		byte[] buf = winBuf[slot];
		if (buf == null)
		{
			buf = (winBuf[slot] = new byte[WIN_SIZE]);
		}
		Interlocked.Increment(ref StatPageReads);
		if (!RawRead(baseAddr, buf, WIN_SIZE))
		{
			winTag[slot] = 0uL;
			window = null;
			return false;
		}
		winTag[slot] = baseAddr;
		window = buf;
		return true;
	}

	// Directe vensterlezing voor de veelgebruikte primitieven: geen BlockCopy naar Tls als de
	// pagina in de cache staat. Valt terug op ReadBlock voor fixture-modus, grenswaarden en
	// lezingen die over een paginagrens liggen.
	private bool Window(ulong a, int n, out byte[] buf, out int off)
	{
		buf = null;
		off = 0;
		if (fixture != null || a < 65536 || a > (ulong)(140737488355327L - n))
		{
			return false;
		}
		ulong baseAddr = a & ~(ulong)(WIN_SIZE - 1);
		int o = (int)(a - baseAddr);
		if (o + n > WIN_SIZE || !PageWindow(baseAddr, out buf))
		{
			buf = null;
			return false;
		}
		off = o;
		return true;
	}

	public ulong Ptr(ulong a)
	{
		if (Window(a, 8, out byte[] buf, out int off))
		{
			return BitConverter.ToUInt64(buf, off);
		}
		if (!ReadBlock(a, Tls, 8))
		{
			return 0uL;
		}
		return BitConverter.ToUInt64(Tls, 0);
	}

	public int DynamicOffsetFromVtable(ulong vtable)
	{
		ulong num = Ptr(vtable - 8);
		return (int)U32(num + 4);
	}

	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

	public static (ulong availPhys, ulong availCommit, uint loadPct) MemoryStatus()
	{
		try
		{
			MEMORYSTATUSEX lpBuffer = new MEMORYSTATUSEX
			{
				dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>()
			};
			if (GlobalMemoryStatusEx(ref lpBuffer))
			{
				return (availPhys: lpBuffer.ullAvailPhys, availCommit: lpBuffer.ullAvailPageFile, loadPct: lpBuffer.dwMemoryLoad);
			}
		}
		catch
		{
		}
		return (availPhys: 0uL, availCommit: 0uL, loadPct: 0u);
	}

	public uint U32(ulong a)
	{
		if (Window(a, 4, out byte[] buf, out int off))
		{
			return BitConverter.ToUInt32(buf, off);
		}
		byte[] tls = Tls;
		if (!ReadBlock(a, tls, 4))
		{
			return 0u;
		}
		return BitConverter.ToUInt32(tls, 0);
	}

	public int I32(ulong a)
	{
		if (Window(a, 4, out byte[] buf, out int off))
		{
			return BitConverter.ToInt32(buf, off);
		}
		byte[] tls = Tls;
		if (!ReadBlock(a, tls, 4))
		{
			return 0;
		}
		return BitConverter.ToInt32(tls, 0);
	}

	public ushort U16(ulong a)
	{
		if (Window(a, 2, out byte[] buf, out int off))
		{
			return BitConverter.ToUInt16(buf, off);
		}
		byte[] tls = Tls;
		if (!ReadBlock(a, tls, 2))
		{
			return 0;
		}
		return BitConverter.ToUInt16(tls, 0);
	}

	public byte U8(ulong a)
	{
		if (Window(a, 1, out byte[] buf, out int off))
		{
			return buf[off];
		}
		byte[] tls = Tls;
		if (!ReadBlock(a, tls, 1))
		{
			return 0;
		}
		return tls[0];
	}

	public string NestedString(ulong addr, int maxLen = 128)
	{
		ulong num = Ptr(addr);
		if (num == 0L)
		{
			return null;
		}
		if (nestedCache.TryGetValue(num, out string cached))
		{
			return cached;
		}
		ulong num2 = Ptr(num);
		string text = ((num2 == 0L) ? null : CStr(num2 + 4, maxLen));
		nestedCache[num] = text;
		return text;
	}

	public string IndirectString(ulong addr, int maxLen = 128)
	{
		ulong num = Ptr(addr);
		if (num == 0L)
		{
			return null;
		}
		if (indirectCache.TryGetValue(num, out string cached))
		{
			return cached;
		}
		string text = CStr(num + 4, maxLen);
		indirectCache[num] = text;
		return text;
	}

	public string CStr(ulong addr, int maxLen)
	{
		if (cstrCache.TryGetValue(addr, out string cached))
		{
			return cached;
		}
		byte[] array = strBuf;
		if (array == null || array.Length < maxLen)
		{
			array = (strBuf = new byte[Math.Max(maxLen, 128)]);
		}
		int len = maxLen;
		if (!ReadBlock(addr, array, len))
		{
			len = 32;
			if (!ReadBlock(addr, array, len))
			{
				return null;
			}
		}
		int i;
		for (i = 0; i < len && array[i] != 0; i++)
		{
		}
		string text = null;
		if (i > 0)
		{
			text = Encoding.UTF8.GetString(array, 0, i).Trim();
			if (text.Length == 0)
			{
				text = null;
			}
		}
		cstrCache[addr] = text;
		return text;
	}

	public ulong[] ArrayAt(ulong rva)
	{
		ulong num = Ptr(GpBase + rva);
		ulong num2 = Ptr(GpBase + rva + 8);
		if (num < 65536 || num2 < num || (num2 - num) % 8 != 0L || num2 - num > 8000000)
		{
			throw new InvalidOperationException("Invalid database array. Load your save and retry.");
		}
		byte[] array = new byte[(uint)(num2 - num)];
		if (!ReadBlock(num, array, array.Length))
		{
			throw new InvalidOperationException("Database changed while reading. Retry with the game paused.");
		}
		ulong[] array2 = new ulong[array.Length / 8];
		Buffer.BlockCopy(array, 0, array2, 0, array.Length);
		return array2;
	}
}
