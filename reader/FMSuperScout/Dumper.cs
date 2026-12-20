using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace FMSuperScout;

internal static class Dumper
{
	internal static Dictionary<int, long> AllOffHist = new Dictionary<int, long>();

	internal static long VtGp;

	internal static int LinkedViaSquad;

	internal static int ClubCount;

	internal static string MyClub;

	internal static string ManagerName;

	internal static int MyClubRep;

	internal static int GameYear;

	internal static DateTime? GameDate;

	internal static string GameVersion;

	internal static bool VersionOk = true;

	internal static ulong DiagMyTeam;

	internal static Dictionary<uint, int> DateVotes = new Dictionary<uint, int>();

	internal static List<string> PhaseLog = new List<string>();

	internal static int DiagStaffRaw;

	internal static int DiagStaffAlsoPlayer;

	internal static HashSet<uint> MultiClub = new HashSet<uint>();

	internal static List<string> MultiClubSample = new List<string>();

	internal static string ScanMode = "external native arrays";

	// Caches per scan: FM deelt land-, club- en teamobjecten over duizenden spelers (in de
	// praktijk 323k land-lezingen voor 228 landen en 259k club-lezingen voor 23k teams).
	// Het resultaat per object bewaren scheelt syscalls, string-allocaties en GC.
	private static readonly Dictionary<ulong, (List<string> names, uint id)> NationCache = new Dictionary<ulong, (List<string>, uint)>();

	private static readonly List<string> EmptyNations = new List<string>();

	private static readonly Dictionary<ulong, (string name, int rep, string div)> ClubCache = new Dictionary<ulong, (string, int, string)>();

	// Vaste attribuutvolgorde voor de dump (en dus de JSON-sleutels): spelers 47 zichtbaar + 5
	// verborgen; staf 21 + Adaptability. Person.Attrs/StaffAttrs zijn byte[] in deze volgorde.
	private static readonly (string key, int off)[] PlayerAttrTable = BuildPlayerAttrTable();

	private static readonly (string key, int off)[] StaffAttrTable = BuildStaffAttrTable();

	private static (string key, int off)[] BuildPlayerAttrTable()
	{
		(string, int)[] array = new (string, int)[Fields.PlayerAttrs.Length + Fields.PlayerHiddenAttrs.Length];
		Fields.PlayerAttrs.CopyTo(array, 0);
		Fields.PlayerHiddenAttrs.CopyTo(array, Fields.PlayerAttrs.Length);
		return array;
	}

	private static (string key, int off)[] BuildStaffAttrTable()
	{
		(string, int)[] array = new (string, int)[Fields.StaffAttrs.Length + 1];
		Fields.StaffAttrs.CopyTo(array, 0);
		array[Fields.StaffAttrs.Length] = ("Adaptability", 0);
		return array;
	}

	// Datum-strings (contract-einde) komen in een handvol waarden voor; één keer formatteren
	// scheelt ~320k DateTime+ToString-aanroepen.
	private static readonly Dictionary<uint, string> FmDateCache = new Dictionary<uint, string>();

	internal static long StatReadPlayerTicks;

	internal static long StatReadStaffTicks;

	internal static string Profile()
	{
		return $"ReadPlayer {StatReadPlayerTicks * 1000 / Stopwatch.Frequency:N0} ms · ReadStaff {StatReadStaffTicks * 1000 / Stopwatch.Frequency:N0} ms";
	}

	private static int ScanDb;

	private static MemScan CurrentScan;

	private const int CLUB_NAME = 192;

	private const int CLUB_SHORT_NAME = 200;

	private static readonly int[] TeamCompOffs = new int[2] { 80, 96 };

	private static readonly Dictionary<int, string> Jobs = new Dictionary<int, string>
	{
		[1] = "Speler",
		[2] = "Coach",
		[3] = "Speler/Coach",
		[4] = "Voorzitter",
		[6] = "Directeur",
		[8] = "Algemeen directeur",
		[10] = "Technisch directeur",
		[12] = "Fysiotherapeut",
		[14] = "Scout",
		[16] = "Manager",
		[17] = "Speler/Manager",
		[20] = "Assistent-manager",
		[21] = "Speler/Assistent-manager",
		[22] = "Media-analist",
		[24] = "Algemeen manager",
		[26] = "Fitnesscoach",
		[27] = "Speler/Fitnesscoach",
		[34] = "Keeperstrainer",
		[35] = "Speler/Keeperstrainer",
		[36] = "Hoofd data-analyse",
		[38] = "Clubarts",
		[40] = "Hoofd sportwetenschap",
		[42] = "Data-analist",
		[44] = "Hoofdscout",
		[45] = "Speler/Hoofdscout",
		[46] = "Arts",
		[48] = "Sportwetenschapper",
		[49] = "Speler/Jeugdtrainer",
		[50] = "Hoofd fysiotherapie",
		[52] = "U19-manager",
		[54] = "Trainer eerste elftal",
		[64] = "Hoofd jeugdopleiding",
		[65] = "Speler/Hoofd jeugd",
		[66] = "Eigenaar",
		[70] = "President",
		[86] = "Loanmanager",
		[88] = "Technisch directeur",
		[144] = "Interim-manager"
	};

	private static string OutDir => ReaderHost.DataDir;

	private static void WriteStatus(string state, int players, int staff, string error = null, double progress = -1.0)
	{
		try
		{
			Directory.CreateDirectory(OutDir);
			string value = ((error == null) ? "" : (",\"error\":\"" + JsonEscape(error) + "\""));
			string value2 = ((progress < 0.0) ? "" : (",\"progress\":" + Math.Clamp(progress, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture)));
			string text = Path.Combine(OutDir, "status.json");
			File.WriteAllText(text + ".tmp", $"{{\"state\":\"{state}\",\"players\":{players},\"staff\":{staff},\"at\":\"{DateTime.Now:s}\"{value2}{value}}}");
			File.Move(text + ".tmp", text, overwrite: true);
		}
		catch
		{
		}
	}

	public static void WriteError(string message)
	{
		WriteStatus("error", 0, 0, message);
	}

	internal static void ReleaseScan()
	{
		MemScan currentScan = CurrentScan;
		CurrentScan = null;
		currentScan?.Dispose();
	}

	private static string JsonEscape(string s)
	{
		s = (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
		return new string(s.Select((char c) => (c >= ' ') ? c : ' ').ToArray());
	}

	private static long Money(uint v)
	{
		if (v != uint.MaxValue)
		{
			return v;
		}
		return -1L;
	}

	private static long MoneyVal(uint v)
	{
		if (v != uint.MaxValue && v != 300000000)
		{
			return v;
		}
		return -1L;
	}

	private static void Money(JsonWriter j, string key, long v)
	{
		if (v < 0)
		{
			j.Null4(key);
		}
		else
		{
			j.Prop(key, v);
		}
	}

	public static void DumpAll()
	{
		Stopwatch sw = Stopwatch.StartNew();
		ReaderHost.Log.LogInfo("FMSuperScout: geheugen scannen…");
		Directory.CreateDirectory(OutDir);
		try
		{
			string text = File.ReadAllText(Path.Combine(OutDir, "scan-config.json"));
			ScanDb = (text.Contains("\"db\":\"women\"") ? 1 : ((text.Contains("\"db\":\"both\"") || text.Contains("\"includeWomen\":true")) ? 2 : 0));
		}
		catch
		{
			ScanDb = 0;
		}
		WriteStatus("scanning", 0, 0);
		GameDate = null;
		MyClub = null;
		ManagerName = null;
		MyClubRep = 0;
		GameYear = 0;
		ClubCount = 0;
		LinkedViaSquad = 0;
		VtGp = 0L;
		DiagMyTeam = 0uL;
		DateVotes = new Dictionary<uint, int>();
		AllOffHist = new Dictionary<int, long>();
		DiagStaffRaw = 0;
		DiagStaffAlsoPlayer = 0;
		MultiClub = new HashSet<uint>();
		MultiClubSample = new List<string>();
		PhaseLog = new List<string>();
		NationCache.Clear();
		ClubCache.Clear();
		FmDateCache.Clear();
		long tPrev = 0L;
		long lastStatusMs = -250L;
		var (num, num2, value) = MemScan.MemoryStatus();
		ReaderHost.Log.LogInfo($"Geheugen: {num / 1048576:N0} MB fysiek vrij · {num2 / 1048576:N0} MB commit vrij · belasting {value}%");
		MemScan memScan = (CurrentScan = new MemScan());
		if (memScan.ImageNote != null)
		{
			ReaderHost.Log.LogWarning(memScan.ImageNote);
		}
		Phase("MemScan-ctor (image-reads)");
		if (memScan.GaBase == 0L)
		{
			ReaderHost.Log.LogError("GameAssembly.dll niet gevonden — kan niet dumpen.");
			WriteError("GameAssembly.dll niet gevonden. Is FM27 goed geladen?");
			return;
		}
		ReaderHost.Log.LogInfo($"Scanregio's: {memScan.ScanRegions.Count}, GameAssembly {memScan.GaBase:X}-{memScan.GaEnd:X}, game_plugin {memScan.GpBase:X}-{memScan.GpEnd:X}");
		DetectGameVersion(memScan);
		if (!VersionOk)
		{
			throw new InvalidOperationException("Unsupported native game library.");
		}
		if (memScan.GpBase == 0L)
		{
			ReaderHost.Log.LogError("game_plugin.dll niet geladen — dump afgebroken, bestaande dump.json blijft staan.");
			WriteError("FM27 is still starting up (game database not loaded yet). Load your save, then try again.");
			return;
		}
		Dictionary<uint, Person> players = new Dictionary<uint, Person>(262144);
		Dictionary<uint, Person> dictionary = new Dictionary<uint, Person>(70000);
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>(16);
		Dictionary<int, long> dictionary3 = new Dictionary<int, long>(16);
		List<(ulong, string, string, int)> list = new List<(ulong, string, string, int)>();
		Dictionary<ulong, uint> dictionary4 = new Dictionary<ulong, uint>(700000);
		List<ulong> list2 = new List<ulong>(32768);
		long num3 = 0L;
		long num4 = 0L;
		long num5 = 0L;
		ulong[] array = memScan.ArrayAt(93165256uL);
		ulong[] array2 = memScan.ArrayAt(93165328uL);
		ulong[] collection = memScan.ArrayAt(93165696uL);
		if (array.Length == 0)
		{
			throw new InvalidOperationException("No loaded save found.");
		}
		list2.AddRange(collection);
		int num6 = 0;
		int num7 = array.Length + array2.Length;
		foreach (ulong item3 in array.Concat(array2))
		{
			bool flag = num6 < array.Length;
			ulong num8 = memScan.Ptr(item3);
			if (!flag && num8 - memScan.GpBase == 85207088)
			{
				num6++;
				continue;
			}
			int num9;
			if (flag)
			{
				num9 = ((num8 - memScan.GpBase == 85207112) ? 896 : 648);
			}
			else
			{
				num9 = ((num8 - memScan.GpBase == 82300796) ? 1088 : 256);
			}
			ulong num10 = item3 + (ulong)num9;
			if (memScan.DynamicOffsetFromVtable(memScan.Ptr(num10)) != num9)
			{
				throw new InvalidOperationException($"Unexpected person layout: index={num6}, player={flag}, vtable={num8 - memScan.GpBase:X}, expected={num9:X}, actual={memScan.DynamicOffsetFromVtable(memScan.Ptr(num10)):X}. Existing data was kept.");
			}
			uint num11 = memScan.U32(num10 + 12);
			if (num11 == 0 || num11 == uint.MaxValue)
			{
				throw new InvalidOperationException("Unreadable person identity.");
			}
			dictionary3[num9] = dictionary3.GetValueOrDefault(num9) + 1;
			num3++;
			num4++;
			num6++;
			if ((num6 & 127) == 0 && sw.ElapsedMilliseconds - lastStatusMs >= 250)
			{
				// Voortgang hooguit 4×/s wegschrijven: elke 128 kandidaten een statusbestand
				// (tmp + rename) kostte in de praktijk seconden aan bestands-I/O (3.100 writes).
				lastStatusMs = sw.ElapsedMilliseconds;
				WriteStatus("scanning", players.Count, dictionary.Count, null, 0.85 * (double)num6 / (double)num7);
			}
			if (num9 == 1088 && DecodeFmDate(memScan.U32(num10 + 136)).year <= 1900)
			{
				continue;
			}
			if (((memScan.U8(num10 + 25) & 0x10) != 0) ? (ScanDb == 0) : (ScanDb == 1))
			{
				num5++;
				continue;
			}
			ushort num12 = memScan.U16(item3 + (ulong)(flag ? 612 : 218));
			ushort num13 = memScan.U16(item3 + (ulong)(flag ? 614 : 220));
			if (num12 > 200 || num13 > 200)
			{
				throw new InvalidOperationException("Invalid ability data.");
			}
			dictionary2[num9] = dictionary2.GetValueOrDefault(num9) + 1;
			if (flag)
			{
				long t0 = Stopwatch.GetTimestamp();
				Person value2 = ReadPlayer(memScan, num10, item3, num11, num12, num13);
				StatReadPlayerTicks += Stopwatch.GetTimestamp() - t0;
				players.TryAdd(num11, value2);
				dictionary4[num10] = num11;
				dictionary4[item3] = num11;
				continue;
			}
			long t1 = Stopwatch.GetTimestamp();
			Person person = ReadStaff(memScan, num10, item3, num11, num12, num13);
			StatReadStaffTicks += Stopwatch.GetTimestamp() - t1;
			dictionary.TryAdd(num11, person);
			if (num9 == 1088)
			{
				var (item, item2, _) = ResolveClub(memScan, num10);
				list.Add((num10, person.Name, item, item2));
			}
		}
		Phase("native database arrays");
		ReaderLog log = ReaderHost.Log;
		string text2 = $"vtables in game_plugin: {num4:N0} van {num3:N0} kandidaten · database: ";
		string? text3;
		if (ScanDb == 2)
		{
			text3 = "beide (niets overgeslagen)";
		}
		else
		{
			text3 = ((ScanDb == 1) ? $"vrouwen ({num5:N0} mannen overgeslagen)" : $"mannen ({num5:N0} vrouwen overgeslagen)");
		}
		log.LogInfo(text2 + text3);
		AllOffHist = dictionary3;
		VtGp = num4;
		WriteStatus("scanning", players.Count, dictionary.Count, null, 0.87);
		HashSet<ulong> hashSet = new HashSet<ulong>(list.Select(((ulong person, string name, string club, int rep) x) => x.person));
		Dictionary<uint, (string, int, int, string)> dictionary5 = new Dictionary<uint, (string, int, int, string)>();
		MultiClub = new HashSet<uint>();
		MultiClubSample = new List<string>();
		DiagMyTeam = 0uL;
		foreach (ulong item4 in list2)
		{
			string text4 = ClubNameOf(memScan, item4);
			if (text4 == null)
			{
				continue;
			}
			ulong num14 = memScan.Ptr(item4 + 24);
			ulong num15 = memScan.Ptr(item4 + 32);
			if (num14 == 0L || num15 <= num14)
			{
				continue;
			}
			ulong num16 = (num15 - num14) / 8;
			if (num16 > 64)
			{
				continue;
			}
			for (ulong num17 = 0uL; num17 < num16; num17++)
			{
				ulong num18 = memScan.Ptr(num14 + num17 * 8);
				if (num18 == 0L)
				{
					continue;
				}
				int num19 = memScan.U8(num18 + 40);
				int num20 = memScan.U16(num18 + 168);
				if ((num20 < 0 || num20 > 12000) ? true : false)
				{
					num20 = 0;
				}
				ulong num21 = memScan.Ptr(num18 + 128);
				if (num21 != 0L && hashSet.Contains(num21) && (MyClub == null || num19 == 0))
				{
					MyClub = text4;
					MyClubRep = num20;
					DiagMyTeam = num18;
				}
				ulong num22 = memScan.Ptr(num18 + 56);
				ulong num23 = memScan.Ptr(num18 + 64);
				if (num22 == 0L || num23 <= num22)
				{
					continue;
				}
				ulong num24 = (num23 - num22) / 8;
				if (num24 > 200)
				{
					continue;
				}
				for (ulong num25 = 0uL; num25 < num24; num25++)
				{
					ulong num26 = memScan.Ptr(num22 + num25 * 8);
					if (num26 != 0L && dictionary4.TryGetValue(num26, out var value3))
					{
						PickSquad(dictionary5, players, value3, text4, num19, num20, CompNameOf(memScan, num18));
					}
				}
			}
		}
		Phase("squad-walk 1 (gedetecteerde clubs)");
		HashSet<ulong> hashSet2 = new HashSet<ulong>();
		foreach (Person value6 in players.Values)
		{
			if (value6.PersonAddr == 0L)
			{
				continue;
			}
			ulong num27 = memScan.Ptr(value6.PersonAddr + 168);
			if (num27 == 0L)
			{
				continue;
			}
			ulong num28 = memScan.Ptr(num27 + 16);
			if (num28 != 0L)
			{
				ulong num29 = memScan.Ptr(num28 + 48);
				if (num29 != 0L)
				{
					hashSet2.Add(num29);
				}
			}
		}
		DateVotes = new Dictionary<uint, int>();
		foreach (ulong item5 in hashSet2)
		{
			string text5 = ClubNameOf(memScan, item5);
			if (text5 == null)
			{
				continue;
			}
			ulong num30 = memScan.Ptr(item5 + 24);
			ulong num31 = memScan.Ptr(item5 + 32);
			if (num30 == 0L || num31 <= num30 || (num31 - num30) % 8 != 0L)
			{
				continue;
			}
			long num32 = (long)((num31 - num30) / 8);
			if (num32 > 24)
			{
				continue;
			}
			for (long num33 = 0L; num33 < num32; num33++)
			{
				ulong num34 = memScan.Ptr(num30 + (ulong)(num33 * 8));
				if (num34 == 0L)
				{
					continue;
				}
				int tt = memScan.U8(num34 + 40);
				int num35 = memScan.U16(num34 + 168);
				if ((num35 < 0 || num35 > 12000) ? true : false)
				{
					num35 = 0;
				}
				ulong num36 = memScan.Ptr(num34 + 160);
				if (num36 != 0L)
				{
					var (num37, num38) = DecodeFmDate(memScan.U32(num36 + 148));
					if (num37 >= 2020 && num37 <= 2060)
					{
						uint key = (uint)((num37 << 16) | num38);
						DateVotes[key] = DateVotes.GetValueOrDefault(key) + 1;
					}
				}
				string div = CompNameOf(memScan, num34);
				ulong num39 = memScan.Ptr(num34 + 56);
				ulong num40 = memScan.Ptr(num34 + 64);
				if (num39 == 0L || num40 <= num39 || (num40 - num39) % 8 != 0L)
				{
					continue;
				}
				long num41 = (long)((num40 - num39) / 8);
				if (num41 > 60)
				{
					continue;
				}
				for (long num42 = 0L; num42 < num41; num42++)
				{
					ulong num43 = memScan.Ptr(num39 + (ulong)(num42 * 8));
					if (num43 == 0L)
					{
						continue;
					}
					uint value4 = 0u;
					int num44 = -1;
					if (dictionary4.TryGetValue(num43, out value4))
					{
						num44 = -2;
					}
					else
					{
						for (int num45 = 0; num45 <= 128; num45 += 8)
						{
							ulong num46 = memScan.Ptr(num43 + (ulong)num45);
							if (num46 != 0L && dictionary4.TryGetValue(num46, out value4))
							{
								num44 = num45;
								break;
							}
						}
					}
					if (num44 != -1)
					{
						PickSquad(dictionary5, players, value4, text5, tt, num35, div);
					}
				}
			}
		}
		Phase("squad-walk 2 (contract-keten-clubs)");
		ReaderHost.Log.LogInfo($"Squad-walk v2: {dictionary5.Count} spelers gekoppeld over {hashSet2.Count} keten-clubs.");
		foreach (Person value7 in players.Values)
		{
			if (dictionary5.TryGetValue(value7.Uid, out var value5))
			{
				(value7.Club, _, _, _) = value5;
				if (value5.Item3 > 0)
				{
					value7.ClubRep = value5.Item3;
				}
				if (value5.Item4 != null)
				{
					value7.Div = value5.Item4;
				}
				value7.TeamType = value5.Item2;
			}
		}
		LinkedViaSquad = dictionary5.Count;
		ClubCount = list2.Count;
		foreach (var item6 in list)
		{
			ulong num47 = memScan.Ptr(item6.Item1 + 168);
			if (num47 != 0L)
			{
				ulong num48 = memScan.Ptr(num47 + 16);
				if (num48 != 0L)
				{
					DiagMyTeam = num48;
					break;
				}
			}
		}
		(ulong, string, string, int) tuple5 = list.FirstOrDefault(((ulong person, string name, string club, int rep) x) => !string.IsNullOrEmpty(x.club));
		if (tuple5.Item1 == 0L && list.Count > 0)
		{
			tuple5 = list[0];
		}
		ManagerName = tuple5.Item2;
		if (MyClub == null)
		{
			MyClub = tuple5.Item3;
			MyClubRep = tuple5.Item4;
		}
		ReaderHost.Log.LogInfo($"Manager: {ManagerName ?? "?"} · club: {MyClub ?? "?"} (rep {MyClubRep}) · {list2.Count} clubs, {dictionary5.Count} spelers via selectie gekoppeld");
		Dictionary<int, int> dictionary6 = new Dictionary<int, int>();
		foreach (Person value8 in players.Values)
		{
			int birthYear = value8.BirthYear;
			if (birthYear >= 1990 && birthYear <= 2100)
			{
				dictionary6[value8.BirthYear] = dictionary6.GetValueOrDefault(value8.BirthYear) + 1;
			}
		}
		int num49 = (from kv in dictionary6
			where kv.Value >= 30
			select kv.Key).DefaultIfEmpty(0).Max();
		GameYear = ((num49 > 0) ? (num49 + 16) : DateTime.Now.Year);
		ReaderHost.Log.LogInfo($"Afgeleid seizoensjaar: {GameYear} (jongste cohort {num49})");
		FindGameDate(memScan, players.Values, dictionary.Values);
		Phase("koppeling + datum + seizoensjaar");
		DiagStaffRaw = dictionary.Count;
		List<uint> list3 = dictionary.Keys.Where((uint uid) => players.ContainsKey(uid)).ToList();
		DiagStaffAlsoPlayer = list3.Count;
		foreach (uint item7 in list3)
		{
			dictionary.Remove(item7);
		}
		ReaderHost.Log.LogInfo($"Speler/staf-ontdubbeling: staf ruw {DiagStaffRaw}, ook speler {DiagStaffAlsoPlayer}, netto staf {dictionary.Count}.");
		ReaderHost.Log.LogInfo($"Gevonden: {players.Count} spelers, {dictionary.Count} staf ({num3:N0} kandidaten, {sw.ElapsedMilliseconds} ms). JSON schrijven…");
		if (players.Count == 0 && dictionary.Count == 0)
		{
			WriteDiag(memScan, players, dictionary, dictionary2, num3, sw.ElapsedMilliseconds);
			ReaderHost.Log.LogError("0 spelers en 0 staf gevonden — dump niet weggeschreven, bestaande dump.json blijft staan.");
			WriteError("The scan found no players. Is your save fully loaded? If it is, FMSuperScout may need an update for this FM version.");
			return;
		}
		WriteStatus("scanning", players.Count, dictionary.Count, null, 0.9);
		if (!array.SequenceEqual(memScan.ArrayAt(93165256uL)) || !array2.SequenceEqual(memScan.ArrayAt(93165328uL)))
		{
			throw new InvalidOperationException("Save changed during reading. Retry with the game paused.");
		}
		WriteJson(players.Values, dictionary.Values);
		Phase("JSON schrijven");
		ReaderHost.Log.LogInfo(MemScan.ReadProfile() + " · " + Profile());
		WriteDiag(memScan, players, dictionary, dictionary2, num3, sw.ElapsedMilliseconds);
		ReaderHost.Log.LogInfo($"Klaar in {sw.ElapsedMilliseconds} ms. Bestand in {OutDir}. " + "Open de FMSuperScout web-app en klik Verversen.");
		WriteStatus("done", players.Count, dictionary.Count);
		void Phase(string name)
		{
			long elapsedMilliseconds = sw.ElapsedMilliseconds;
			PhaseLog.Add($"{name}: {elapsedMilliseconds - tPrev} ms");
			tPrev = elapsedMilliseconds;
		}
	}

	private static Person ReadPlayer(MemScan m, ulong person, ulong pl, uint uid, ushort ca, ushort pa)
	{
		Person person2 = new Person
		{
			Uid = uid,
			Ca = ca,
			Pa = pa,
			IsPlayer = true,
			Attrs = new byte[PlayerAttrTable.Length]
		};
		person2.Name = ReadName(m, person);
		Person person3 = person2;
		(int, int) tuple = DecodeFmDate(m.U32(person + 136));
		person2.BirthYear = tuple.Item1;
		person3.BirthDoy = tuple.Item2;
		person2.Age = AgeFrom(person2.BirthYear, person2.BirthDoy);
		person2.Nat = ReadNation(m, person);
		person2.NatId = ReadNationId(m, person);
		person2.Height = m.U16(pl + 558);
		int height = person2.Height;
		if ((height < 140 || height > 220) ? true : false)
		{
			person2.Height = 0;
		}
		byte[] attrs = person2.Attrs;
		(string, int)[] playerAttrs = Fields.PlayerAttrs;
		for (height = 0; height < playerAttrs.Length; height++)
		{
			attrs[height] = (byte)Attr(m, pl + 351 + (ulong)playerAttrs[height].Item2);
		}
		playerAttrs = Fields.PlayerHiddenAttrs;
		for (height = 0; height < playerAttrs.Length; height++)
		{
			attrs[Fields.PlayerAttrs.Length + height] = (byte)Attr(m, pl + 351 + (ulong)playerAttrs[height].Item2);
		}
		int num3 = Attr(m, pl + 351 + 24);
		int num4 = Attr(m, pl + 351 + 25);
		ref string foot = ref person2.Foot;
		string text;
		if (num4 >= 14 && num3 >= 14)
		{
			text = "Beide";
		}
		else
		{
			text = ((num4 >= num3) ? "Rechts" : "Links");
		}
		foot = text;
		// Posities: zelfde selectie als de oude LINQ-keten (waarden >= max(15, top-2), aflopend
		// op waarde, gelijke waarden in Fields.Positions-volgorde; valt terug op de hoogste),
		// maar zonder List/LINQ-allocaties per speler.
		playerAttrs = Fields.Positions;
		Span<int> posVals = stackalloc int[playerAttrs.Length];
		int top = 0;
		for (height = 0; height < playerAttrs.Length; height++)
		{
			int num5 = m.U8(pl + 336 + (ulong)playerAttrs[height].Item2);
			posVals[height] = num5;
			if (num5 > top)
			{
				top = num5;
			}
		}
		List<string> posArr = new List<string>(4);
		int threshold = Math.Max(15, top - 2);
		for (int want = top; want >= threshold && want >= 1; want--)
		{
			for (height = 0; height < playerAttrs.Length; height++)
			{
				if (posVals[height] == want)
				{
					posArr.Add(playerAttrs[height].Item1);
				}
			}
		}
		if (posArr.Count == 0 && top > 0)
		{
			for (height = 0; height < playerAttrs.Length; height++)
			{
				if (posVals[height] == top)
				{
					posArr.Add(playerAttrs[height].Item1);
					break;
				}
			}
		}
		person2.PosArr = posArr;
		person2.Value = MoneyVal(m.U32(pl + 564));
		person2.GuideValue = Money(m.U32(pl + 568));
		ulong num6 = m.Ptr(person + 168);
		if (num6 != 0L)
		{
			person2.Wage = Money(m.U32(num6 + 32));
			person2.Expires = FmDateIso(m.U32(num6 + 72));
			byte b = m.U8(num6 + 87);
			person2.Listed = (b & 1) != 0 || (b & 8) != 0;
			person2.LoanListed = (b & 2) != 0;
			person2.StatusFlags = b;
			person2.NotForSale = (b & 0x10) != 0;
			person2.SetForRelease = (b & 0x20) != 0;
		}
		person2.CurRep = m.U16(pl + 608);
		person2.WorldRep = m.U16(pl + 610);
		person2.Ambition = ClampAttr(m.U8(person + 113));
		person2.Loyalty = ClampAttr(m.U8(person + 114));
		person2.Professionalism = ClampAttr(m.U8(person + 116));
		person2.Adaptability = ClampAttr(m.U8(person + 112));
		person2.Pressure = ClampAttr(m.U8(person + 115));
		person2.Sportsmanship = ClampAttr(m.U8(person + 117));
		person2.Temperament = ClampAttr(m.U8(person + 118));
		person2.Controversy = ClampAttr(m.U8(person + 119));
		person2.PersonAddr = person;
		person2.PlAddr = pl;
		person2.Gender = (((m.U8(person + 25) & 0x10) != 0) ? 1 : 0);
		(string name, int rep, string div) tuple5 = ResolveClub(m, person);
		string item3 = tuple5.name;
		int item4 = tuple5.rep;
		string item5 = tuple5.div;
		person2.Club = item3;
		person2.ClubRep = item4;
		person2.Div = item5;
		person2.OwnerClub = item3;
		return person2;
	}

	private static Person ReadStaff(MemScan m, ulong person, ulong st, uint uid, ushort ca, ushort pa)
	{
		Person person2 = new Person
		{
			Uid = uid,
			Ca = ca,
			Pa = pa,
			IsPlayer = false,
			StaffAttrs = new byte[StaffAttrTable.Length]
		};
		person2.Name = ReadName(m, person);
		Person person3 = person2;
		(int, int) tuple = DecodeFmDate(m.U32(person + 136));
		person2.BirthYear = tuple.Item1;
		person3.BirthDoy = tuple.Item2;
		person2.Age = AgeFrom(person2.BirthYear, person2.BirthDoy);
		person2.Nat = ReadNation(m, person);
		person2.NatId = ReadNationId(m, person);
		byte[] staffAttrs2 = person2.StaffAttrs;
		(string, int)[] staffAttrs = Fields.StaffAttrs;
		for (int i = 0; i < staffAttrs.Length; i++)
		{
			var (key, num) = staffAttrs[i];
			staffAttrs2[i] = (byte)(IsRawStaffAttr(key) ? ClampAttr(m.U8(st + 16 + (ulong)num)) : Attr(m, st + 16 + (ulong)num));
		}
		staffAttrs2[Fields.StaffAttrs.Length] = (byte)ClampAttr(m.U8(person + 112));
		ulong num2 = m.Ptr(person + 168);
		if (num2 != 0L)
		{
			person2.Wage = Money(m.U32(num2 + 32));
			person2.Expires = FmDateIso(m.U32(num2 + 72));
			person2.JobId = m.U8(num2 + 38);
			person2.Job = JobName(person2.JobId);
		}
		if (string.IsNullOrEmpty(person2.Job))
		{
			person2.Job = "Staflid";
		}
		person2.Gender = (((m.U8(person + 25) & 0x10) != 0) ? 1 : 0);
		(string name, int rep, string div) tuple3 = ResolveClub(m, person);
		string item = tuple3.name;
		string item2 = tuple3.div;
		person2.Club = item;
		person2.Div = item2;
		return person2;
	}

	private static int Attr(MemScan m, ulong addr)
	{
		int raw = m.U8(addr);
		int value = (raw * 2 + 5) / 10;
		if (value > 20)
		{
			return 20;
		}
		return value;
	}

	private static int ClampAttr(int raw)
	{
		if (raw < 1 || raw > 20)
		{
			return 0;
		}
		return raw;
	}

	private static string ReadName(MemScan m, ulong person)
	{
		string text = m.NestedString(person + 96);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		string text2 = m.NestedString(person + 80);
		string text3 = m.NestedString(person + 88);
		bool hasFirst = !string.IsNullOrEmpty(text2);
		bool hasSecond = !string.IsNullOrEmpty(text3);
		if (hasFirst && hasSecond)
		{
			return text2 + " " + text3;
		}
		if (hasFirst)
		{
			return text2;
		}
		if (hasSecond)
		{
			return text3;
		}
		return null;
	}

	private static (List<string> names, uint id) NationInfo(MemScan m, ulong person)
	{
		ulong num = m.Ptr(person + 104);
		if (num == 0L)
		{
			return (EmptyNations, 0u);
		}
		if (NationCache.TryGetValue(num, out var cached))
		{
			return cached;
		}
		string text = m.IndirectString(num + 32) ?? m.IndirectString(num + 48);
		List<string> names = ((text != null) ? new List<string> { text } : EmptyNations);
		uint id = m.U32(num + 12);
		if (id == uint.MaxValue)
		{
			id = 0u;
		}
		var info = (names, id);
		NationCache[num] = info;
		return info;
	}

	private static List<string> ReadNation(MemScan m, ulong person)
	{
		return NationInfo(m, person).names;
	}

	private static uint ReadNationId(MemScan m, ulong person)
	{
		return NationInfo(m, person).id;
	}

	private static void PickSquad(Dictionary<uint, (string club, int tt, int rep, string div)> squad, Dictionary<uint, Person> players, uint uid, string cname, int tt, int trep, string div)
	{
		if (!squad.TryGetValue(uid, out (string, int, int, string) value))
		{
			squad[uid] = (cname, tt, trep, div);
			return;
		}
		bool flag;
		if (value.Item1 == cname)
		{
			flag = tt < value.Item2;
		}
		else
		{
			string text = (players.TryGetValue(uid, out var value2) ? value2.OwnerClub : null);
			bool flag2 = text != null && value.Item1 == text;
			bool flag3 = text != null && cname == text;
			flag = ((flag2 != flag3) ? flag2 : (tt < value.Item2));
			if (MultiClub.Add(uid) && MultiClubSample.Count < 25)
			{
				string value3 = value2?.Name ?? "?";
				string text2;
				if (!flag)
				{
					(text2, _, _, _) = value;
				}
				else
				{
					text2 = cname;
				}
				string value4 = text2;
				string text3;
				if (flag)
				{
					(text3, _, _, _) = value;
				}
				else
				{
					text3 = cname;
				}
				string value5 = text3;
				MultiClubSample.Add($"{value3,-24} speelt: {value4}  ·  ook in selectie: {value5}  ·  moederclub: {text ?? "-"}");
			}
		}
		if (flag)
		{
			squad[uid] = (cname, tt, trep, div);
		}
	}

	private static (string name, int rep, string div) ResolveClub(MemScan m, ulong person)
	{
		ulong num = m.Ptr(person + 168);
		if (num == 0L)
		{
			return (name: null, rep: 0, div: null);
		}
		ulong num2 = m.Ptr(num + 16);
		if (num2 == 0L)
		{
			return (name: null, rep: 0, div: null);
		}
		if (ClubCache.TryGetValue(num2, out var cached))
		{
			return cached;
		}
		int num3 = m.U16(num2 + 168);
		if ((num3 < 0 || num3 > 12000) ? true : false)
		{
			num3 = 0;
		}
		ulong num4 = m.Ptr(num2 + 48);
		var result = (name: (num4 == 0L) ? null : ClubNameOf(m, num4), rep: num3, div: CompNameOf(m, num2));
		ClubCache[num2] = result;
		return result;
	}

	private static string CompNameOf(MemScan m, ulong team)
	{
		int[] teamCompOffs = TeamCompOffs;
		foreach (int num in teamCompOffs)
		{
			ulong num2 = m.Ptr(team + (ulong)num);
			if (num2 != 0L)
			{
				string text = m.IndirectString(num2 + 64);
				if (!PlausibleClub(text))
				{
					text = m.IndirectString(num2 + 72);
				}
				if (PlausibleClub(text))
				{
					return text;
				}
			}
		}
		return null;
	}

	private static string ClubNameOf(MemScan m, ulong club)
	{
		string text = m.IndirectString(club + 192) ?? m.IndirectString(club + 200);
		if (!PlausibleClub(text))
		{
			return null;
		}
		return text;
	}

	private static bool PlausibleClub(string s)
	{
		bool flag = string.IsNullOrEmpty(s);
		if (!flag)
		{
			int length = s.Length;
			bool flag2 = ((length < 2 || length > 48) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		foreach (char c in s)
		{
			if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
			{
				num++;
			}
			else if (c > '\u007f' && (!char.IsLetter(c) || (c > 'ɏ' && (c < 'Ḁ' || c > 'ỿ'))))
			{
				num2++;
			}
		}
		if (num >= 2)
		{
			return num2 == 0;
		}
		return false;
	}

	private static string JobName(int v)
	{
		if (!Jobs.TryGetValue(v, out var value))
		{
			return null;
		}
		return value;
	}

	private static (int year, int doy) DecodeFmDate(uint raw)
	{
		int num = (int)(raw >> 16);
		int num2 = (int)(raw & 0x1FF);
		bool flag = ((num < 1900 || num > 2100) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((num2 < 1 || num2 > 366) ? true : false);
			flag2 = flag3;
		}
		if (flag2)
		{
			return (year: 0, doy: 0);
		}
		return (year: num, doy: num2);
	}

	private static string FmDateIso(uint raw)
	{
		if (FmDateCache.TryGetValue(raw, out string cached))
		{
			return cached;
		}
		string result = null;
		var (num, num2) = DecodeFmDate(raw);
		if (num >= 2000 && num2 <= (DateTime.IsLeapYear(num) ? 366 : 365))
		{
			try
			{
				result = new DateTime(num, 1, 1).AddDays(num2 - 1).ToString("yyyy-MM-dd");
			}
			catch
			{
				result = null;
			}
		}
		FmDateCache[raw] = result;
		return result;
	}

	private static int AgeFrom(int year, int doy)
	{
		if (year == 0)
		{
			return 0;
		}
		return AgeAt(year, doy, GameDate ?? DateTime.Now);
	}

	private static int AgeAt(int year, int doy, DateTime now)
	{
		int num = now.Year - year - ((doy > now.DayOfYear) ? 1 : 0);
		if (num < 0 || num > 80)
		{
			return 0;
		}
		return num;
	}

	private static void DetectGameVersion(MemScan mem)
	{
		GameVersion = null;
		VersionOk = false;
		try
		{
			if (!string.IsNullOrEmpty(mem.GpPath))
			{
				GameVersion = FileVersionInfo.GetVersionInfo(mem.GpPath).ProductVersion;
				if (!string.IsNullOrEmpty(GameVersion))
				{
					VersionOk = GameVersion == "27.2.1+2536568";
					ReaderHost.Log.LogInfo($"game_plugin.dll versie {GameVersion} (offsets gepind op {"27.2.1+2536568"}.x → {(VersionOk ? "ok" : "AFWIJKEND")})");
				}
			}
		}
		catch (Exception ex)
		{
			ReaderHost.Log.LogWarning("Versiedetectie mislukt: " + ex.Message);
		}
	}

	private static void FindGameDate(MemScan mem, IEnumerable<Person> players, IEnumerable<Person> staff)
	{
		GameDate = null;
		try
		{
			uint num = 0u;
			if (DiagMyTeam != 0L)
			{
				ulong num2 = mem.Ptr(DiagMyTeam + 160);
				if (num2 != 0L)
				{
					int[] array = new int[2] { 148, 24 };
					foreach (int num3 in array)
					{
						var (num4, num5) = DecodeFmDate(mem.U32(num2 + (ulong)num3));
						if (num4 >= GameYear - 1 && num4 <= GameYear + 1)
						{
							num = (uint)((num4 << 16) | num5);
							break;
						}
					}
				}
			}
			if (num != 0)
			{
				(int year, int doy) tuple2 = DecodeFmDate(num);
				int item = tuple2.year;
				int item2 = tuple2.doy;
				GameDate = new DateTime(item, 1, 1).AddDays(item2 - 1);
				GameYear = item;
				foreach (Person item3 in players.Concat(staff))
				{
					if (item3.BirthYear > 0)
					{
						item3.Age = AgeAt(item3.BirthYear, item3.BirthDoy, GameDate.Value);
					}
				}
				ReaderHost.Log.LogInfo($"In-game datum via team-schema: {GameDate.Value:yyyy-MM-dd} (kruischeck {DateVotes.GetValueOrDefault(num)} teamstemmen)");
			}
			else
			{
				ReaderHost.Log.LogInfo("In-game datum: team-schema niet leesbaar — bron blijft 'derived'.");
			}
		}
		catch (Exception ex)
		{
			ReaderHost.Log.LogWarning("Datum-bepaling mislukt: " + ex.Message);
		}
	}

	private static void WriteJson(IEnumerable<Person> players, IEnumerable<Person> staff)
	{
		string text = Path.Combine(OutDir, "dump.json");
		string text2 = text + ".tmp";
		using JsonWriter jsonWriter = new JsonWriter(text2);
		jsonWriter.BeginObj();
		jsonWriter.Key("meta");
		jsonWriter.BeginObj();
		jsonWriter.Prop("generated", DateTime.Now.ToString("s"));
		int num = ((GameYear > 0) ? GameYear : DateTime.Now.Year);
		DateTime? gameDate = GameDate;
		if (gameDate.HasValue)
		{
			jsonWriter.Prop("gameDate", gameDate.GetValueOrDefault().ToString("yyyy-MM-dd"));
			jsonWriter.Prop("gameDateSource", "estimated");
		}
		else
		{
			jsonWriter.Prop("gameDate", $"{num:D4}-{DateTime.Now:MM-dd}");
			jsonWriter.Prop("gameDateSource", "derived");
		}
		jsonWriter.Prop("gameYear", num);
		jsonWriter.Prop("readerVersion", "1.5.0-fm27.2");
		jsonWriter.Prop("steamBuildId", "27314995");
		jsonWriter.Prop("gameVersion", GameVersion);
		jsonWriter.Prop("supportedVersion", "27.2.1+2536568");
		jsonWriter.Prop("versionOk", VersionOk);
		jsonWriter.Prop("manager", ManagerName);
		jsonWriter.Prop("myClub", MyClub);
		jsonWriter.Prop("myClubRep", MyClubRep);
		jsonWriter.Prop("currency", "GBP");
		jsonWriter.Prop("source", "FMSuperScout external reader v1.5.0-fm27.2");
		jsonWriter.EndObj();
		int num2 = 0;
		int num3 = 0;
		if (players is ICollection<Person> collection)
		{
			num2 += collection.Count;
		}
		if (staff is ICollection<Person> collection2)
		{
			num2 += collection2.Count;
		}
		int players2 = ((players is ICollection<Person> collection3) ? collection3.Count : 0);
		int staff2 = ((staff is ICollection<Person> collection4) ? collection4.Count : 0);
		jsonWriter.Key("players");
		jsonWriter.BeginArr();
		foreach (Person player in players)
		{
			WritePerson(jsonWriter, player, isPlayer: true);
			WriteJsonProgress(++num3, num2, players2, staff2);
		}
		jsonWriter.EndArr();
		jsonWriter.Key("staff");
		jsonWriter.BeginArr();
		foreach (Person item in staff)
		{
			WritePerson(jsonWriter, item, isPlayer: false);
			WriteJsonProgress(++num3, num2, players2, staff2);
		}
		jsonWriter.EndArr();
		jsonWriter.EndObj();
		jsonWriter.Close();
		File.Move(text2, text, overwrite: true);
	}

	private static void WriteJsonProgress(int written, int total, int players, int staff)
	{
		if (total > 0 && written % 8192 == 0)
		{
			WriteStatus("scanning", players, staff, null, 0.9 + 0.1 * (double)written / (double)total);
		}
	}

	private static void WritePerson(JsonWriter j, Person p, bool isPlayer)
	{
		j.BeginObj();
		j.Prop("id", p.Uid);
		j.Prop("name", p.Name ?? "?");
		j.Prop("age", p.Age);
		if (p.BirthYear > 0)
		{
			j.Prop("dob", $"{p.BirthYear:D4}");
			j.Prop("birthYear", p.BirthYear);
			j.Prop("birthDoy", p.BirthDoy);
		}
		j.Key("nat");
		j.BeginArr();
		foreach (string item in p.Nat)
		{
			j.Val(item);
		}
		j.EndArr();
		if (p.NatId != 0)
		{
			j.Prop("natId", p.NatId);
		}
		j.Prop("club", p.Club);
		if (isPlayer && p.OwnerClub != null && p.OwnerClub != p.Club)
		{
			j.Prop("ownerClub", p.OwnerClub);
		}
		j.Prop("div", p.Div);
		if (p.Gender == 1)
		{
			j.Prop("gender", 1L);
		}
		j.Prop("ca", p.Ca);
		j.Prop("pa", p.Pa);
		Money(j, "wage", p.Wage);
		j.Prop("expires", p.Expires);
		if (isPlayer)
		{
			j.Prop("pos", string.Join(", ", p.PosArr));
			j.Key("posArr");
			j.BeginArr();
			foreach (string item2 in p.PosArr)
			{
				j.Val(item2);
			}
			j.EndArr();
			if (p.TeamType >= 0)
			{
				j.Prop("teamType", p.TeamType);
			}
			j.Prop("foot", p.Foot);
			if (p.Height > 0)
			{
				j.Prop("height", p.Height);
			}
			Money(j, "value", p.Value);
			Money(j, "askingPrice", p.Value);
			j.Null4("wageDemand");
			j.Prop("listed", p.Listed);
			j.Prop("loanListed", p.LoanListed);
			j.Prop("notForSale", p.NotForSale);
			j.Prop("setForRelease", p.SetForRelease);
			j.Prop("clubRep", p.ClubRep);
			j.Prop("worldRep", p.WorldRep);
			j.Prop("ambition", p.Ambition);
			j.Prop("loyalty", p.Loyalty);
			j.Prop("professionalism", p.Professionalism);
			j.Prop("adaptability", p.Adaptability);
			j.Prop("pressure", p.Pressure);
			j.Prop("sportsmanship", p.Sportsmanship);
			j.Prop("temperament", p.Temperament);
			j.Prop("controversy", p.Controversy);
			j.Key("attrs");
			j.BeginObj();
			for (int i = 0; i < PlayerAttrTable.Length; i++)
			{
				j.Key(PlayerAttrTable[i].key);
				j.Val((long)p.Attrs[i]);
			}
			j.EndObj();
		}
		else
		{
			j.Prop("job", p.Job);
			if (p.JobId > 0)
			{
				j.Prop("jobId", p.JobId);
			}
			j.Key("staffAttrs");
			j.BeginObj();
			for (int i = 0; i < StaffAttrTable.Length; i++)
			{
				j.Key(StaffAttrTable[i].key);
				j.Val((long)p.StaffAttrs[i]);
			}
			j.EndObj();
		}
		j.EndObj();
	}

	private static void WriteDiag(MemScan m, Dictionary<uint, Person> players, Dictionary<uint, Person> staff, Dictionary<int, int> hist, long candidates, long ms)
	{
		try
		{
			using StreamWriter streamWriter = new StreamWriter(Path.Combine(OutDir, "diagnostics.txt"), append: false);
			streamWriter.WriteLine($"FMSuperScout diagnostics — {DateTime.Now}");
			var (num, num2, value) = MemScan.MemoryStatus();
			streamWriter.WriteLine($"Scanregio's: {m.ScanRegions.Count}  ·  leesbron: {ScanMode}");
			streamWriter.WriteLine($"Geheugen (na scan): {num / 1048576:N0} MB fysiek vrij · {num2 / 1048576:N0} MB commit vrij · belasting {value}%");
			if (m.ImageNote != null)
			{
				streamWriter.WriteLine("Let op: " + m.ImageNote);
			}
			streamWriter.WriteLine($"GameAssembly.dll: {m.GaBase:X}-{m.GaEnd:X}");
			streamWriter.WriteLine($"game_plugin.dll:  {m.GpBase:X}-{m.GpEnd:X}");
			streamWriter.WriteLine($"Kandidaten: {candidates:N0}  (vtable in game_plugin: {VtGp:N0})");
			streamWriter.WriteLine($"Spelers: {players.Count}  Staf: {staff.Count}  Tijd: {ms} ms");
			streamWriter.WriteLine($"Staf ruw: {DiagStaffRaw}  ·  ook speler (verwijderd als dubbel): {DiagStaffAlsoPlayer}  ·  netto staf: {staff.Count}");
			streamWriter.WriteLine("Fasen: " + string.Join(" · ", PhaseLog));
			streamWriter.WriteLine(MemScan.ReadProfile() + " · " + Profile());
			streamWriter.WriteLine();
			if (!VersionOk)
			{
				streamWriter.WriteLine("=== REPIN-HINTS (gameversie wijkt af van gepinde 27.2.1+2536568.x) ===");
				streamWriter.WriteLine($"Gepind: speler=0x{648:X} speler+staf=0x{896:X} staf=0x{256:X} manager=0x{1088:X}");
				streamWriter.WriteLine("Kandidaten nu (grootste class-pieken hieronder). Vuistregels: elke class toont");
				streamWriter.WriteLine("als twee pieken 0x28 uit elkaar (neem de laagste van het paar); de staf-piek is");
				streamWriter.WriteLine("groter dan de spelerpiek; manager is een mini-piek (~2). Volledige werkwijze:");
				streamWriter.WriteLine("docs/repin-guide.md in de repo. Na het pinnen: SUPPORTED_* in Fields.cs bijwerken.");
				streamWriter.WriteLine();
			}
			streamWriter.WriteLine("=== Class-offsets (meta+4) met plausibele UID, top 15 ===");
			foreach (KeyValuePair<int, long> item in AllOffHist.OrderByDescending((KeyValuePair<int, long> x) => x.Value).Take(15))
			{
				streamWriter.WriteLine($"  0x{item.Key:X} ({item.Key,5}) : {item.Value:N0}");
			}
			streamWriter.WriteLine();
			streamWriter.WriteLine("Matches per offset (speler/staf-filter geslaagd):");
			foreach (KeyValuePair<int, int> item2 in hist.OrderByDescending((KeyValuePair<int, int> x) => x.Value))
			{
				streamWriter.WriteLine($"  0x{item2.Key:X} ({item2.Key}) : {item2.Value}");
			}
			streamWriter.WriteLine();
			streamWriter.WriteLine($"Mijn club: {ManagerName} · {MyClub} · reputatie={MyClubRep}");
			streamWriter.WriteLine($"Clubs gedetecteerd: {ClubCount} · spelers via selectie gekoppeld: {LinkedViaSquad}");
			DateTime? gameDate = GameDate;
			streamWriter.WriteLine("In-game datum: " + ((!gameDate.HasValue) ? "derived" : (gameDate.GetValueOrDefault().ToString("yyyy-MM-dd") + " (team-schema, ≈ speeldag)")) + " · game-versie: " + (GameVersion ?? "?"));
			streamWriter.WriteLine();
			streamWriter.WriteLine("Sample spelers (eerste 12):");
			foreach (Person item3 in players.Values.Take(12))
			{
				streamWriter.WriteLine($"  {item3.Name} lft={item3.Age} CA={item3.Ca} PA={item3.Pa} pos={string.Join("/", item3.PosArr)} club={item3.Club} div={item3.Div} val={item3.Value} exp={item3.Expires}");
			}
			streamWriter.WriteLine();
			streamWriter.WriteLine("Sample staf (eerste 8):");
			foreach (Person item4 in staff.Values.Take(8))
			{
				streamWriter.WriteLine($"  {item4.Name} lft={item4.Age} CA={item4.Ca} PA={item4.Pa} rol={item4.Job} club={item4.Club}");
			}
			streamWriter.WriteLine();
			streamWriter.WriteLine("=== Contract-statusflags (bit-histogram over spelers) ===");
			int[] array = new int[8];
			foreach (Person value4 in players.Values)
			{
				for (int num3 = 0; num3 < 8; num3++)
				{
					if ((value4.StatusFlags & (1 << num3)) != 0)
					{
						array[num3]++;
					}
				}
			}
			streamWriter.WriteLine("  bit0=Listed bit1=LoanListed? bit3=ByRequest bit4=NotForSale bit5=Release");
			for (int num4 = 0; num4 < 8; num4++)
			{
				if (array[num4] > 0)
				{
					streamWriter.WriteLine($"  bit{num4}: {array[num4]:N0}");
				}
			}
			streamWriter.WriteLine("Sample te huur (bit 1, eerste 8) — check deze in FM (Transferstatus: te huur?):");
			foreach (Person item5 in players.Values.Where((Person x) => x.LoanListed).Take(8))
			{
				streamWriter.WriteLine($"  {item5.Name} lft={item5.Age} club={item5.Club}");
			}
			streamWriter.WriteLine();
			List<Person> list = players.Values.Where((Person x) => x.OwnerClub != null && x.OwnerClub != x.Club).ToList();
			streamWriter.WriteLine($"=== Huur-overzicht: {list.Count:N0} huurrelaties (moederclub ≠ huidige club) ===");
			streamWriter.WriteLine($"  spelers in meer dan één clubselectie: {MultiClub.Count:N0}");
			IOrderedEnumerable<IGrouping<int, Person>> source = from x in list
				group x by x.TeamType into g
				orderby g.Key
				select g;
			streamWriter.WriteLine("  per teamtype: " + string.Join(" · ", source.Select((IGrouping<int, Person> g) => $"tt{g.Key}={g.Count():N0}")));
			if (MyClub != null)
			{
				int value2 = Enumerable.Count(list, (Person x) => x.Club == MyClub);
				int value3 = Enumerable.Count(list, (Person x) => x.OwnerClub == MyClub);
				streamWriter.WriteLine($"  bij mijn club: {value2} gehuurd · {value3} verhuurd");
			}
			streamWriter.WriteLine("  Eerste 40:");
			foreach (Person item6 in list.Take(40))
			{
				streamWriter.WriteLine($"    {item6.Name,-24} speelt: {item6.Club ?? "-"}  ·  moederclub: {item6.OwnerClub}");
			}
			streamWriter.WriteLine();
			streamWriter.WriteLine("=== Speler in twee clubselecties (steekproef, check in FM) ===");
			foreach (string item7 in MultiClubSample)
			{
				streamWriter.WriteLine("  " + item7);
			}
		}
		catch (Exception ex)
		{
			ReaderHost.Log.LogWarning("Diag schrijven mislukt: " + ex.Message);
		}
	}

	private static bool IsRawStaffAttr(string key)
	{
		if (!(key == "Jeugd") && !(key == "Authority"))
		{
			return false;
		}
		return true;
	}
}
