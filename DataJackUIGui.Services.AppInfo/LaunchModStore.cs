using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DataJackUIGui.Services.AppInfo;

public class LaunchModStore
{
	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");

	private static readonly string FilePath = Path.Combine(Dir, "launchmods.json");

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	private readonly object _gate = new object();

	private Dictionary<int, LaunchMod> _mods = new Dictionary<int, LaunchMod>();

	private readonly string _path;

	public bool IsEmpty
	{
		get
		{
			lock (_gate)
			{
				return _mods.Count == 0;
			}
		}
	}

	public IReadOnlyList<LaunchMod> All
	{
		get
		{
			lock (_gate)
			{
				return _mods.Values.ToList();
			}
		}
	}

	public LaunchModStore()
		: this(FilePath)
	{
	}

	internal LaunchModStore(string path)
	{
		_path = path;
		Load();
	}

	public LaunchMod? Get(int appId)
	{
		lock (_gate)
		{
			return _mods.GetValueOrDefault(appId);
		}
	}

	public void Save(int appId, uint changeNumber, IReadOnlyList<LaunchOption> current, IReadOnlyList<LaunchOption> desired)
	{
		lock (_gate)
		{
			if (!_mods.TryGetValue(appId, out LaunchMod? mod))
			{
				mod = new LaunchMod
				{
					AppId = appId,
					ChangeNumber = changeNumber,
					Original = current.Select((LaunchOption o) => o.Clone()).ToList()
				};
				_mods[appId] = mod;
			}
			mod.Desired = desired.Select((LaunchOption o) => o.Clone()).ToList();
			mod.SavedAt = DateTime.UtcNow;
			Persist();
		}
	}

	public void Remove(int appId)
	{
		lock (_gate)
		{
			if (_mods.Remove(appId))
			{
				Persist();
			}
		}
	}

	public bool Rebase(int appId, uint currentChangeNumber, IReadOnlyList<LaunchOption> currentOriginal)
	{
		lock (_gate)
		{
			if (!_mods.TryGetValue(appId, out LaunchMod? mod) || mod.ChangeNumber == currentChangeNumber)
			{
				return false;
			}
			mod.ChangeNumber = currentChangeNumber;
			mod.Original = currentOriginal.Select((LaunchOption o) => o.Clone()).ToList();
			Persist();
			return true;
		}
	}

	private void Load()
	{
		try
		{
			if (!File.Exists(_path))
			{
				return;
			}
			List<LaunchMod>? loaded = JsonSerializer.Deserialize<List<LaunchMod>>(File.ReadAllText(_path), JsonOpts);
			if (loaded != null)
			{
				_mods = loaded.ToDictionary((LaunchMod m) => m.AppId);
			}
		}
		catch
		{
			try
			{
				File.Move(_path, _path + ".corrupt", overwrite: true);
			}
			catch
			{
			}
			_mods = new Dictionary<int, LaunchMod>();
		}
	}

	private void Persist()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
			if (_mods.Count == 0)
			{
				if (File.Exists(_path))
				{
					File.Delete(_path);
				}
				return;
			}
			string tmp = _path + ".tmp";
			File.WriteAllText(tmp, JsonSerializer.Serialize(_mods.Values.ToList(), JsonOpts));
			try
			{
				if (File.Exists(_path))
				{
					File.Copy(_path, _path + ".bak", overwrite: true);
				}
			}
			catch
			{
			}
			File.Move(tmp, _path, overwrite: true);
		}
		catch
		{
		}
	}

	public static bool Differs(IReadOnlyList<LaunchOption> a, IReadOnlyList<LaunchOption> b)
	{
		if (a.Count != b.Count)
		{
			return true;
		}
		for (int i = 0; i < a.Count; i++)
		{
			LaunchOption launchOption = a[i];
			LaunchOption y = b[i];
			LaunchOption x = launchOption;
			if (x.Index != y.Index || x.Executable != y.Executable || x.Arguments != y.Arguments || x.WorkingDir != y.WorkingDir || x.Description != y.Description || x.Type != y.Type || x.OsList != y.OsList || x.OsArch != y.OsArch || x.BetaKey != y.BetaKey || x.OwnsDlc != y.OwnsDlc)
			{
				return true;
			}
		}
		return false;
	}
}
