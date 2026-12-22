using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DataJackUIGui.Services.AppInfo;

public class LaunchOptionsService
{
	private const int MaxBackups = 1;

	private readonly Func<string?> _appInfoPath;

	private readonly Func<bool> _isSteamRunning;

	private readonly Action _stopSteam;

	private readonly Action _startSteam;

	private readonly LaunchModStore _store;

	private readonly string? _backupDir;

	public LaunchModStore Store => _store;

	public string? AppInfoPath => _appInfoPath();

	public bool IsAvailable
	{
		get
		{
			string? p = AppInfoPath;
			if (p != null)
			{
				return File.Exists(p);
			}
			return false;
		}
	}

	public LaunchOptionsService(SteamService steam, LaunchModStore store)
		: this(delegate
		{
			string? effectivePath = steam.EffectivePath;
			return (effectivePath == null) ? null : Path.Combine(effectivePath, "appcache", "appinfo.vdf");
		}, SteamService.IsSteamRunning, steam.StopSteam, delegate
		{
			steam.StartSteam();
		}, store, null)
	{
	}

	internal LaunchOptionsService(Func<string?> appInfoPath, Func<bool> isSteamRunning, Action stopSteam, Action startSteam, LaunchModStore store, string? backupDir)
	{
		_appInfoPath = appInfoPath;
		_isSteamRunning = isSteamRunning;
		_stopSteam = stopSteam;
		_startSteam = startSteam;
		_store = store;
		_backupDir = backupDir;
	}

	public LaunchState? Read(int appId)
	{
		string? path = AppInfoPath;
		if (path == null || !File.Exists(path))
		{
			return null;
		}
		using AppInfoFile file = new AppInfoFile(path);
		VdfTable? body = file.ReadAppBody(appId);
		if (body == null)
		{
			return null;
		}
		List<LaunchOption> current = LaunchOption.ReadAll(body);
		uint changeNumber = file.Entries[appId].ChangeNumber;
		_store.Rebase(appId, changeNumber, current);
		return new LaunchState(appId, changeNumber, current, body.GetTable("config")?.GetText("installdir"), _store.Get(appId) != null);
	}

	public void Stage(int appId, uint changeNumber, IReadOnlyList<LaunchOption> current, IReadOnlyList<LaunchOption> desired)
	{
		_store.Save(appId, changeNumber, current, desired);
	}

	public IReadOnlyList<LaunchOption>? StageRestore(int appId)
	{
		return _store.Get(appId)?.Original;
	}

	public ApplyResult Reapply(IReadOnlyList<int> appIds, bool restartSteam = true)
	{
		Dictionary<int, IReadOnlyList<LaunchOption>> edits = new Dictionary<int, IReadOnlyList<LaunchOption>>();
		foreach (int appId in appIds)
		{
			LaunchMod? mod = _store.Get(appId);
			if (mod != null)
			{
				edits[appId] = mod.Desired;
			}
		}
		return Apply(edits, restartSteam);
	}

	public ApplyResult RestoreAll(bool restartSteam = true)
	{
		List<LaunchMod> all = _store.All.DistinctBy((LaunchMod launchMod) => launchMod.AppId).ToList();
		if (all.Count == 0)
		{
			return new ApplyResult(Ok: true);
		}
		ApplyResult apply = Apply(((IEnumerable<LaunchMod>)all).ToDictionary((Func<LaunchMod, int>)((LaunchMod launchMod) => launchMod.AppId), (Func<LaunchMod, IReadOnlyList<LaunchOption>>)((LaunchMod launchMod) => launchMod.Original)), restartSteam);
		if (apply.Ok)
		{
			foreach (LaunchMod m in all)
			{
				_store.Remove(m.AppId);
			}
		}
		return apply;
	}

	public ApplyResult Apply(IReadOnlyDictionary<int, IReadOnlyList<LaunchOption>> edits, bool restartSteam)
	{
		string? path = AppInfoPath;
		if (path == null || !File.Exists(path))
		{
			return new ApplyResult(Ok: false, "Steam's appinfo cache wasn't found.");
		}
		if (edits.Count == 0)
		{
			return new ApplyResult(Ok: true);
		}
		bool wasRunning = _isSteamRunning();
		if (wasRunning)
		{
			_stopSteam();
		}
		string tmp = path + ".datajackui.tmp";
		try
		{
			Backup(path, _backupDir ?? DefaultBackupDir(path));
			Dictionary<int, VdfTable> replacements = new Dictionary<int, VdfTable>();
			using (AppInfoFile file = new AppInfoFile(path))
			{
				foreach (KeyValuePair<int, IReadOnlyList<LaunchOption>> edit in edits)
				{
					edit.Deconstruct(out var key, out var value);
					int appId = key;
					IReadOnlyList<LaunchOption> options = value;
					VdfTable? root = file.ReadApp(appId);
					VdfTable? body = root?.GetTable("appinfo");
					if (root != null && body != null)
					{
						LaunchOption.WriteAll(body, options);
						replacements[appId] = root;
					}
				}
				if (replacements.Count == 0)
				{
					return new ApplyResult(Ok: true, null, wasRunning);
				}
				file.SaveAs(tmp, replacements);
			}
			File.Move(tmp, path, overwrite: true);
			return new ApplyResult(Ok: true, null, wasRunning);
		}
		catch (Exception ex)
		{
			return new ApplyResult(Ok: false, ex.Message, wasRunning);
		}
		finally
		{
			try
			{
				if (File.Exists(tmp))
				{
					File.Delete(tmp);
				}
			}
			catch
			{
			}
			if (wasRunning && restartSteam)
			{
				_startSteam();
			}
		}
	}

	public IReadOnlyList<int> FindDrifted()
	{
		if (!_store.IsEmpty)
		{
			string? path = AppInfoPath;
			if (path != null && File.Exists(path))
			{
				try
				{
					using AppInfoFile file = new AppInfoFile(path);
					List<int> drifted = new List<int>();
					foreach (LaunchMod mod in _store.All)
					{
						VdfTable? body = file.ReadAppBody(mod.AppId);
						if (body != null && LaunchModStore.Differs(LaunchOption.ReadAll(body), mod.Desired))
						{
							drifted.Add(mod.AppId);
						}
					}
					return drifted;
				}
				catch
				{
					return Array.Empty<int>();
				}
			}
		}
		return Array.Empty<int>();
	}

	private static string DefaultBackupDir(string appInfoPath)
	{
		return Path.Combine(Path.GetDirectoryName(appInfoPath)!, "datajackui-backup");
	}

	private static void Backup(string path, string backupDir)
	{
		try
		{
			long size = new FileInfo(path).Length;
			if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(backupDir))!).AvailableFreeSpace < size * 2)
			{
				return;
			}
			Directory.CreateDirectory(backupDir);
			string dest = Path.Combine(backupDir, $"appinfo-{DateTime.Now:yyyyMMdd-HHmmss}.vdf");
			File.Copy(path, dest, overwrite: true);
			foreach (FileInfo old in (from f in new DirectoryInfo(backupDir).GetFiles("appinfo-*.vdf")
				orderby f.CreationTimeUtc descending
				select f).Skip(1))
			{
				try
				{
					old.Delete();
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}
}
