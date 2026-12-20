using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace FMSuperScout;

internal static class ReaderHost
{
	public const string Version = "1.5.0-fm27.2";

	public static int ProcessId;

	public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FMSuperScout", "FM27");

	public static readonly ReaderLog Log = new ReaderLog();

	public static object Probe()
	{
		string text = Registry.GetValue("HKEY_CURRENT_USER\\Software\\Valve\\Steam", "SteamPath", null) as string;
		if (text == null)
		{
			text = Registry.GetValue("HKEY_LOCAL_MACHINE\\SOFTWARE\\WOW6432Node\\Valve\\Steam", "InstallPath", null) as string;
		}
		if (text == null)
		{
			throw new Exception("Steam installation not found.");
		}
		List<string> list = new List<string> { text };
		string path = Path.Combine(text, "steamapps", "libraryfolders.vdf");
		if (File.Exists(path))
		{
			foreach (Match item in Regex.Matches(File.ReadAllText(path), "\"path\"\\s*\"([^\"]+)\""))
			{
				list.Add(item.Groups[1].Value.Replace("\\\\", "\\"));
			}
		}
		foreach (string item2 in list.Distinct())
		{
			string path2 = Path.Combine(item2, "steamapps", "appmanifest_4530370.acf");
			if (!File.Exists(path2))
			{
				continue;
			}
			string acf = File.ReadAllText(path2);
			string fullPath = Path.GetFullPath(Path.Combine(item2, "steamapps", "common", Get("installdir")));
			InlineArray5<string> buffer = default;
			buffer[0] = fullPath;
			buffer[1] = "fm_Data";
			buffer[2] = "Plugins";
			buffer[3] = "x86_64";
			buffer[4] = "game_plugin.dll";
			string text2 = Path.Combine(buffer);
			string text3 = (File.Exists(text2) ? FileVersionInfo.GetVersionInfo(text2).ProductVersion : null);
			bool supported = text3 == "27.2.1+2536568" && Get("buildid") == "27314995";
			ProcessId = 0;
			Process[] processesByName = Process.GetProcessesByName("fm");
			foreach (Process process in processesByName)
			{
				using (process)
				{
					try
					{
						if (string.Equals(process.MainModule.FileName, Path.Combine(fullPath, "fm.exe"), StringComparison.OrdinalIgnoreCase))
						{
							ProcessId = process.Id;
						}
					}
					catch
					{
					}
				}
			}
			return new
			{
				installed = true,
				running = (ProcessId != 0),
				supported = supported,
				processId = ProcessId,
				gameDir = fullPath,
				productVersion = text3,
				steamBuildId = Get("buildid")
			};
			string Get(string key)
			{
				return Regex.Match(acf, "\"" + key + "\"\\s*\"([^\"]+)\"").Groups[1].Value;
			}
		}
		return new
		{
			installed = false,
			running = false,
			supported = false,
			processId = 0
		};
	}

	public static int Main(string[] args)
	{
		if (args.Length == 0 || (args[0] != "probe" && args[0] != "dump"))
		{
			Console.Error.WriteLine("Usage: FMSuperScout.Reader probe | dump [--data-dir path]");
			return 2;
		}
		if (args.Length == 3 && args[1] == "--data-dir")
		{
			DataDir = Path.GetFullPath(args[2]);
		}
		try
		{
			JsonElement jsonElement = JsonSerializer.SerializeToElement(Probe());
			if (args[0] == "probe")
			{
				Console.WriteLine(jsonElement);
				return 0;
			}
			Directory.CreateDirectory(DataDir);
			using Mutex mutex = new Mutex(initiallyOwned: false, "Local\\FMSuperScoutFM27Dump");
			bool flag;
			try
			{
				flag = mutex.WaitOne(0);
			}
			catch (AbandonedMutexException)
			{
				flag = true;
			}
			if (!flag)
			{
				Console.Error.WriteLine("A read is already running.");
				return 3;
			}
			try
			{
				if (!jsonElement.GetProperty("supported").GetBoolean())
				{
					throw new Exception("Unsupported FM build. Expected Steam 27314995 / 27.2.1+2536568.");
				}
				if (ProcessId == 0)
				{
					throw new Exception("Start FM27 and load your save first.");
				}
				Dumper.DumpAll();
				return (!(JsonDocument.Parse(File.ReadAllText(Path.Combine(DataDir, "status.json"))).RootElement.GetProperty("state").GetString() == "done")) ? 1 : 0;
			}
			finally
			{
				Dumper.ReleaseScan();
				mutex.ReleaseMutex();
			}
		}
		catch (Exception ex2)
		{
			Log.LogError(ex2.Message);
			Dumper.WriteError(ex2.Message);
			return 1;
		}
	}
}
