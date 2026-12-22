using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace DataJackUIGui.Services;

public class SteamService(SettingsService settings)
{
	private static readonly (RegistryHive Hive, RegistryView View, string SubKey, string Value)[] RegistryLocations = new(RegistryHive, RegistryView, string, string)[3]
	{
		(RegistryHive.CurrentUser, RegistryView.Registry64, "SOFTWARE\\Valve\\Steam", "SteamPath"),
		(RegistryHive.LocalMachine, RegistryView.Registry64, "SOFTWARE\\WOW6432Node\\Valve\\Steam", "InstallPath"),
		(RegistryHive.LocalMachine, RegistryView.Registry64, "SOFTWARE\\Valve\\Steam", "InstallPath")
	};

	public string? AutoDetectedPath => DetectFromRegistry();

	public string? EffectivePath
	{
		get
		{
			string? overridePath = settings.SteamPathOverride;
			if (string.IsNullOrWhiteSpace(overridePath))
			{
				return AutoDetectedPath;
			}
			return Normalize(overridePath);
		}
	}

	public bool IsOverridden => !string.IsNullOrWhiteSpace(settings.SteamPathOverride);

	public static string? SteamLanguage
	{
		get
		{
			try
			{
				using RegistryKey? key = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64).OpenSubKey("SOFTWARE\\Valve\\Steam");
				return (key?.GetValue("Language") is string { Length: >0 } s) ? s.Trim().ToLowerInvariant() : null;
			}
			catch
			{
				return null;
			}
		}
	}

	public bool IsValid
	{
		get
		{
			if (EffectivePath != null)
			{
				return File.Exists(SteamExePathFor(EffectivePath));
			}
			return false;
		}
	}

	public string? DataLuaDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "config", "datalua");
		}
	}

	public string? LuaDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "config", "lua");
		}
	}

	public string? StPlugInDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "config", "stplug-in");
		}
	}

	public string? PreferredLuaDir
	{
		get
		{
			string? ld = LuaDir;
			string? text;
			if (ld == null || !Directory.Exists(ld))
			{
				string? spd = StPlugInDir;
				if (spd != null && Directory.Exists(spd))
				{
					return spd;
				}
				string? dld = DataLuaDir;
				if (dld != null && Directory.Exists(dld))
				{
					return dld;
				}
				text = StPlugInDir;
				if (text == null)
				{
					return DataLuaDir;
				}
			}
			else
			{
				text = ld;
			}
			return text;
		}
	}

	public IEnumerable<string> LuaSearchDirs
	{
		get
		{
			string? p = EffectivePath;
			if (p != null)
			{
				yield return Path.Combine(p, "config", "stplug-in");
				yield return Path.Combine(p, "config", "lua");
				yield return Path.Combine(p, "config", "datalua");
			}
		}
	}

	public string? DepotCacheDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "depotcache");
		}
	}

	public string? LegacyDepotCacheDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "config", "depotcache");
		}
	}

	public string? SteamAppsDir
	{
		get
		{
			string? p = EffectivePath;
			if (p == null)
			{
				return null;
			}
			return Path.Combine(p, "steamapps");
		}
	}

	public static string SteamExePathFor(string steamPath)
	{
		return Path.Combine(steamPath, "steam.exe");
	}

	public string? GetPrimarySteamId64()
	{
		string? steamPath = EffectivePath;
		if (steamPath == null)
		{
			return null;
		}
		string loginUsers = Path.Combine(steamPath, "config", "loginusers.vdf");
		if (File.Exists(loginUsers))
		{
			try
			{
				MatchCollection matchCollection = Regex.Matches(File.ReadAllText(loginUsers), "\"(7656119\\d+)\"\\s*\\{([^}]+)\\}", RegexOptions.Singleline);
				string? firstId = null;
				foreach (Match item in matchCollection)
				{
					string id = item.Groups[1].Value;
					string block = item.Groups[2].Value;
					if (firstId == null)
					{
						firstId = id;
					}
					if (block.Contains("\"AutoLogin\"") && (block.Contains("\"1\"") || block.Contains('1')))
					{
						return id;
					}
					if (block.Contains("\"MostRecent\"") && (block.Contains("\"1\"") || block.Contains('1')))
					{
						return id;
					}
				}
				if (firstId != null)
				{
					return firstId;
				}
			}
			catch
			{
			}
		}
		string userdata = Path.Combine(steamPath, "userdata");
		if (Directory.Exists(userdata))
		{
			try
			{
				foreach (string item2 in Directory.EnumerateDirectories(userdata))
				{
					if (uint.TryParse(Path.GetFileName(item2), out var accountId) && accountId != 0)
					{
						return (76561197960265728uL + (ulong)accountId).ToString();
					}
				}
			}
			catch
			{
			}
		}
		return null;
	}

	public static void OpenUrl(string url)
	{
		Process.Start(new ProcessStartInfo(url)
		{
			UseShellExecute = true
		});
	}

	public static void RevealInExplorer(string filePath)
	{
		Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + filePath + "\"")
		{
			UseShellExecute = true
		});
	}

	public static bool ShowInExplorer(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return false;
		}
		try
		{
			if (File.Exists(path))
			{
				RevealInExplorer(path);
				return true;
			}
			if (Directory.Exists(path))
			{
				Process.Start(new ProcessStartInfo(path)
				{
					UseShellExecute = true
				});
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public static bool CopyToClipboard(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		try
		{
			Clipboard.SetText(text);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static bool IsSteamRunning()
	{
		Process[] procs = Process.GetProcessesByName("steam");
		try
		{
			return procs.Length != 0;
		}
		finally
		{
			Process[] array = procs;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
	}

	public void StopSteam()
	{
		Process[] processesByName = Process.GetProcessesByName("steam");
		foreach (Process proc in processesByName)
		{
			try
			{
				proc.Kill(entireProcessTree: true);
				proc.WaitForExit(8000);
			}
			catch
			{
			}
			finally
			{
				proc.Dispose();
			}
		}
	}

	public bool StartSteam()
	{
		string? path = EffectivePath;
		if (path == null)
		{
			return false;
		}
		string exe = SteamExePathFor(path);
		if (!File.Exists(exe))
		{
			return false;
		}
		try
		{
			Process.Start(new ProcessStartInfo(exe)
			{
				UseShellExecute = true,
				Arguments = "-cef-enable-debugging"
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool RestartSteam()
	{
		StopSteam();
		return StartSteam();
	}

	public bool ClearAppCacheAndRestart(long? targetAppId = null)
	{
		StopSteam();
		try
		{
			string? steamDir = EffectivePath;
			if (steamDir != null)
			{
				string appcache = Path.Combine(steamDir, "appcache");
				if (Directory.Exists(appcache))
				{
					string appinfo = Path.Combine(appcache, "appinfo.vdf");
					string path = Path.Combine(appcache, "packageinfo.vdf");
					TryDeleteWithRetry(appinfo);
					TryDeleteWithRetry(path);
				}
				if (targetAppId.HasValue)
				{
					string? appsDir = SteamAppsDir;
					if (appsDir != null)
					{
						TryDeleteWithRetry(Path.Combine(appsDir, $"appmanifest_{targetAppId.Value}.acf"));
						string downloading = Path.Combine(appsDir, "downloading", targetAppId.Value.ToString());
						if (Directory.Exists(downloading))
						{
							try
							{
								Directory.Delete(downloading, recursive: true);
							}
							catch
							{
							}
						}
					}
				}
			}
		}
		catch
		{
		}
		return StartSteam();
	}

	private static void TryDeleteWithRetry(string path)
	{
		if (!File.Exists(path))
		{
			return;
		}
		for (int i = 0; i < 5; i++)
		{
			try
			{
				File.Delete(path);
				break;
			}
			catch
			{
				Thread.Sleep(200);
			}
		}
	}

	private static string? DetectFromRegistry()
	{
		(RegistryHive, RegistryView, string, string)[] registryLocations = RegistryLocations;
		for (int i = 0; i < registryLocations.Length; i++)
		{
			var (hive, view, subKey, value) = registryLocations[i];
			try
			{
				using RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view);
				using RegistryKey? key = baseKey.OpenSubKey(subKey);
				if (key?.GetValue(value) is string raw && !string.IsNullOrWhiteSpace(raw))
				{
					string path = Normalize(raw);
					if (File.Exists(SteamExePathFor(path)))
					{
						return path;
					}
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static string Normalize(string path)
	{
		try
		{
			return Path.GetFullPath(path.Trim().Replace('/', '\\'));
		}
		catch
		{
			return path.Trim().Replace('/', '\\');
		}
	}
}
