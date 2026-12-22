using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class DemoService
{
	private static readonly string DemoFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "demo_games.json");

	private readonly SteamService _steam;

	private readonly SteamLibraryService _library;

	private readonly SteamDepotInfo _depots;

	private readonly ToastService _toast;

	private readonly IceBreakerIpcClient _ipc;

	private readonly ConcurrentDictionary<long, DemoGameEntry> _activeDemos = new ConcurrentDictionary<long, DemoGameEntry>();

	private readonly ConcurrentDictionary<long, DateTime> _startedTimes = new ConcurrentDictionary<long, DateTime>();

	private readonly ConcurrentDictionary<long, bool> _notifiedOneMinuteWarning = new ConcurrentDictionary<long, bool>();

	private CancellationTokenSource? _watchCts;

	public DemoService(SteamService steam, SteamLibraryService library, SteamDepotInfo depots, ToastService toast, IceBreakerIpcClient ipc)
	{
		_steam = steam;
		_library = library;
		_depots = depots;
		_toast = toast;
		_ipc = ipc;
		LoadDemos();
		StartWatcher();
	}

	public bool IsDemoApp(long appId)
	{
		return _activeDemos.ContainsKey(appId);
	}

	public void RegisterDemo(long appId, string gameTitle)
	{
		DemoGameEntry entry = new DemoGameEntry(appId, gameTitle, null, DateTime.UtcNow);
		_activeDemos[appId] = entry;
		SaveDemos();
		_ = ResolveAndCacheExesAsync(appId);
	}

	private void LoadDemos()
	{
		try
		{
			if (!File.Exists(DemoFilePath))
			{
				return;
			}
			List<DemoGameEntry>? list = JsonSerializer.Deserialize<List<DemoGameEntry>>(File.ReadAllText(DemoFilePath));
			if (list == null)
			{
				return;
			}
			foreach (DemoGameEntry item in list)
			{
				if (!item.Expired)
				{
					_activeDemos[item.AppId] = item;
				}
			}
		}
		catch
		{
		}
	}

	private void SaveDemos()
	{
		try
		{
			string? dir = Path.GetDirectoryName(DemoFilePath);
			if (!string.IsNullOrEmpty(dir))
			{
				Directory.CreateDirectory(dir);
			}
			File.WriteAllText(DemoFilePath, JsonSerializer.Serialize(_activeDemos.Values.ToList(), new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch
		{
		}
	}

	private async Task ResolveAndCacheExesAsync(long appId)
	{
		try
		{
			string? installDir = _library.GetInstallDir(appId);
			if (installDir == null)
			{
				return;
			}
			AppDepotInfo? depotInfo = await _depots.GetAsync(appId);
			string? targetExe = null;
			if (depotInfo is not null)
			{
				IReadOnlyList<string> launchExes = depotInfo.LaunchExes;
				if (launchExes != null && launchExes.Count > 0)
				{
					targetExe = depotInfo.LaunchExes.Select((string rel) => Path.Combine(installDir, rel)).FirstOrDefault(File.Exists);
				}
			}
			if (targetExe == null && Directory.Exists(installDir))
			{
				targetExe = Directory.EnumerateFiles(installDir, "*.exe", SearchOption.AllDirectories).FirstOrDefault((string p) => !p.Contains("redist", StringComparison.OrdinalIgnoreCase) && !p.Contains("setup", StringComparison.OrdinalIgnoreCase) && !p.Contains("crash", StringComparison.OrdinalIgnoreCase) && !p.Contains("unins", StringComparison.OrdinalIgnoreCase));
			}
			if (targetExe != null && _activeDemos.TryGetValue(appId, out DemoGameEntry? entry))
			{
				_activeDemos[appId] = entry with
				{
					ExePath = targetExe
				};
				SaveDemos();
			}
		}
		catch
		{
		}
	}

	private void StartWatcher()
	{
		_watchCts?.Cancel();
		_watchCts?.Dispose();
		CancellationTokenSource cts = (_watchCts = new CancellationTokenSource());
		Task.Run(async delegate
		{
			while (!cts.Token.IsCancellationRequested)
			{
				try
				{
					await Task.Delay(2000, cts.Token);
					await CheckRunningDemosAsync();
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch
				{
				}
			}
		}, cts.Token);
	}

	private async Task CheckRunningDemosAsync()
	{
		if (_activeDemos.IsEmpty)
		{
			return;
		}
		Process[] procs = Process.GetProcesses();
		foreach (KeyValuePair<long, DemoGameEntry> activeDemo in _activeDemos)
		{
			activeDemo.Deconstruct(out var key, out var value);
			long appId = key;
			DemoGameEntry demo = value;
			string? exeName = null;
			if (!string.IsNullOrEmpty(demo.ExePath))
			{
				exeName = Path.GetFileNameWithoutExtension(demo.ExePath);
			}
			if (string.IsNullOrEmpty(exeName) && _library.GetInstallDir(appId) != null)
			{
				await ResolveAndCacheExesAsync(appId);
				if (_activeDemos.TryGetValue(appId, out DemoGameEntry? updated) && !string.IsNullOrEmpty(updated.ExePath))
				{
					exeName = Path.GetFileNameWithoutExtension(updated.ExePath);
				}
			}
			if (string.IsNullOrEmpty(exeName))
			{
				continue;
			}
			List<Process> matchingProcs = procs.Where((Process p) => string.Equals(p.ProcessName, exeName, StringComparison.OrdinalIgnoreCase)).ToList();
			if (matchingProcs.Count <= 0)
			{
				continue;
			}
			if (!_startedTimes.TryGetValue(appId, out var startTime))
			{
				startTime = DateTime.UtcNow;
				_startedTimes[appId] = startTime;
				_toast.Show("Demo Started", "You have 10 minutes of demo gameplay for " + demo.GameTitle + ".");
			}
			TimeSpan elapsed = DateTime.UtcNow - startTime;
			TimeSpan remaining = TimeSpan.FromMinutes(demo.TimeLimitMinutes) - elapsed;
			if (remaining <= TimeSpan.FromMinutes(1.0) && remaining > TimeSpan.Zero)
			{
				if (_notifiedOneMinuteWarning.TryAdd(appId, value: true))
				{
					_toast.Show("Demo Expiring Soon", "1 minute remaining for " + demo.GameTitle + " before demo closes and files are removed.", error: true);
				}
			}
			else if (remaining <= TimeSpan.Zero)
			{
				_toast.Show("Demo Expired", "Time's up! Force closing " + demo.GameTitle + " and removing files.", error: true);
				await ExpireAndCleanupGameAsync(appId, demo, matchingProcs);
			}
		}
	}

	public async Task ExpireAndCleanupGameAsync(long appId, DemoGameEntry demo, List<Process>? runningProcs = null)
	{
		_ = 2;
		try
		{
			if (runningProcs != null)
			{
				foreach (Process p in runningProcs)
				{
					try
					{
						if (!p.HasExited)
						{
							p.Kill(entireProcessTree: true);
						}
					}
					catch
					{
					}
				}
			}
			else if (!string.IsNullOrEmpty(demo.ExePath))
			{
				Process[] processesByName = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(demo.ExePath));
				foreach (Process p2 in processesByName)
				{
					try
					{
						if (!p2.HasExited)
						{
							p2.Kill(entireProcessTree: true);
						}
					}
					catch
					{
					}
				}
			}
			await Task.Delay(1000);
			string? installDir = _library.GetInstallDir(appId);
			if (installDir != null && Directory.Exists(installDir))
			{
				try
				{
					Directory.Delete(installDir, recursive: true);
				}
				catch
				{
				}
			}
			string? steamRoot = _steam.EffectivePath;
			if (steamRoot != null)
			{
				string mainAcf = Path.Combine(steamRoot, "steamapps", $"appmanifest_{appId}.acf");
				if (File.Exists(mainAcf))
				{
					try
					{
						File.Delete(mainAcf);
					}
					catch
					{
					}
				}
				string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
				if (File.Exists(vdf))
				{
					try
					{
						foreach (Match item in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s*\"([^\"]+)\""))
						{
							string libPath = item.Groups[1].Value.Replace("\\\\", "\\");
							string acf = Path.Combine(libPath, "steamapps", $"appmanifest_{appId}.acf");
							if (File.Exists(acf))
							{
								try
								{
									File.Delete(acf);
								}
								catch
								{
								}
							}
							string otherCommon = Path.Combine(libPath, "steamapps", "common");
							if (installDir != null && Directory.Exists(installDir) && installDir.StartsWith(otherCommon, StringComparison.OrdinalIgnoreCase))
							{
								try
								{
									Directory.Delete(installDir, recursive: true);
								}
								catch
								{
								}
							}
						}
					}
					catch
					{
					}
				}
				string luaPath = Path.Combine(steamRoot, "config", "stplug-in", $"{appId}.lua");
				if (File.Exists(luaPath))
				{
					try
					{
						File.Delete(luaPath);
					}
					catch
					{
					}
				}
				string depotCache = Path.Combine(steamRoot, "depotcache");
				if (Directory.Exists(depotCache))
				{
					try
					{
						foreach (long depotId in _library.GetInstalledDepots(appId).Keys)
						{
							string[] files = Directory.GetFiles(depotCache, $"{depotId}_*.manifest");
							foreach (string f in files)
							{
								try
								{
									File.SetAttributes(f, FileAttributes.Normal);
									File.Delete(f);
								}
								catch
								{
								}
							}
						}
					}
					catch
					{
					}
				}
				try
				{
					await _ipc.LockAppAsync((uint)appId);
					await _ipc.ReloadManifestsAsync();
				}
				catch
				{
				}
			}
			_activeDemos.TryRemove(appId, out _);
			_startedTimes.TryRemove(appId, out var _);
			_notifiedOneMinuteWarning.TryRemove(appId, out var _);
			SaveDemos();
		}
		catch
		{
		}
	}
}
