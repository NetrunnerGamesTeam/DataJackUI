using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DataJackUIGui.Services.Downloads;
using Microsoft.Win32;

namespace DataJackUIGui.Services;

public class CacheService
{
	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");

	private static readonly string FilePath = Path.Combine(Dir, "cache.json");

	private static readonly string TmpPath = FilePath + ".tmp";

	private readonly object _gate = new object();

	private CacheData _cache = new CacheData();

	private const string RegSubKey = "Software\\DataJackUI";

	private const string RegOnboardingComplete = "OnboardingComplete";

	public string? OpenSteamToolsInstalledVersion
	{
		get
		{
			return _cache.OpenSteamToolsInstalledVersion;
		}
		set
		{
			_cache.OpenSteamToolsInstalledVersion = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? OpenSteamToolsInstalledZipDigest
	{
		get
		{
			return _cache.OpenSteamToolsInstalledZipDigest;
		}
		set
		{
			_cache.OpenSteamToolsInstalledZipDigest = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? DepotDownloaderVersion
	{
		get
		{
			return _cache.DepotDownloaderVersion;
		}
		set
		{
			_cache.DepotDownloaderVersion = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public long DepotDownloaderCheckedAtMs
	{
		get
		{
			return _cache.DepotDownloaderCheckedAtMs;
		}
		set
		{
			_cache.DepotDownloaderCheckedAtMs = value;
			Save();
		}
	}

	public string? SteamlessVersion
	{
		get
		{
			return _cache.SteamlessVersion;
		}
		set
		{
			_cache.SteamlessVersion = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public long SteamlessCheckedAtMs
	{
		get
		{
			return _cache.SteamlessCheckedAtMs;
		}
		set
		{
			_cache.SteamlessCheckedAtMs = value;
			Save();
		}
	}

	public string? SteamAutoCrackVersion
	{
		get
		{
			return _cache.SteamAutoCrackVersion;
		}
		set
		{
			_cache.SteamAutoCrackVersion = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public long SteamAutoCrackCheckedAtMs
	{
		get
		{
			return _cache.SteamAutoCrackCheckedAtMs;
		}
		set
		{
			_cache.SteamAutoCrackCheckedAtMs = value;
			Save();
		}
	}

	public bool OnboardingComplete
	{
		get
		{
			if (_cache.OnboardingComplete)
			{
				return true;
			}
			try
			{
				using RegistryKey? key = Registry.CurrentUser.OpenSubKey("Software\\DataJackUI");
				if (key?.GetValue("OnboardingComplete") is int val && val == 1)
				{
					_cache.OnboardingComplete = true;
					return true;
				}
			}
			catch
			{
			}
			return _cache.OnboardingComplete;
		}
		set
		{
			_cache.OnboardingComplete = value;
			try
			{
				using RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\DataJackUI");
				key?.SetValue("OnboardingComplete", value ? 1 : 0, RegistryValueKind.DWord);
			}
			catch
			{
			}
			Save();
		}
	}

	public CacheService()
	{
		Load();
	}

	public IReadOnlyList<long> GetSteamApiRequestTimes()
	{
		return _cache.SteamApiRequestTimes;
	}

	public void SaveSteamApiRequestTimes(IEnumerable<long> times)
	{
		_cache.SteamApiRequestTimes = times.ToList();
		Save();
	}

	public IReadOnlyCollection<string> GetDonatedAppIds()
	{
		return _cache.DonatedAppIds;
	}

	public void SaveDonatedAppIds(IEnumerable<string> appIds)
	{
		_cache.DonatedAppIds = appIds.Distinct().ToList();
		Save();
	}

	public IReadOnlyList<long> GetHardwareAppIds()
	{
		return _cache.HardwareAppIds;
	}

	public long GetHardwareAppIdsFetchedAt()
	{
		return _cache.HardwareAppIdsFetchedAtMs;
	}

	public void SaveHardwareAppIds(IEnumerable<long> ids, long fetchedAtMs)
	{
		_cache.HardwareAppIds = ids.Distinct().ToList();
		_cache.HardwareAppIdsFetchedAtMs = fetchedAtMs;
		Save();
	}

	public IReadOnlyList<long> GetDenuvoActiveAppIds()
	{
		return _cache.DenuvoActiveAppIds;
	}

	public IReadOnlyList<long> GetDenuvoRemovedAppIds()
	{
		return _cache.DenuvoRemovedAppIds;
	}

	public long GetDenuvoAppIdsFetchedAt()
	{
		return _cache.DenuvoAppIdsFetchedAtMs;
	}

	public void SaveDenuvoAppIds(IEnumerable<long> activeIds, IEnumerable<long> removedIds, long fetchedAtMs)
	{
		_cache.DenuvoActiveAppIds = activeIds.Distinct().ToList();
		_cache.DenuvoRemovedAppIds = removedIds.Distinct().ToList();
		_cache.DenuvoAppIdsFetchedAtMs = fetchedAtMs;
		Save();
	}

	public IReadOnlyList<long> GetLoadedAppIds()
	{
		return _cache.LoadedAppIds;
	}

	public void SaveLoadedAppIds(IEnumerable<long> ids)
	{
		_cache.LoadedAppIds = ids.Distinct().ToList();
		Save();
	}

	public IReadOnlyList<DownloadHistoryRecord> GetDownloadHistory()
	{
		return _cache.DownloadHistory;
	}

	public void SaveDownloadHistory(IEnumerable<DownloadHistoryRecord> records, int cap = 100)
	{
		_cache.DownloadHistory = records.OrderByDescending((DownloadHistoryRecord r) => r.CompletedAtMs).Take(cap).ToList();
		Save();
	}

	public void ClearLoadedAppIds()
	{
		_cache.LoadedAppIds = new List<long>();
		Save();
	}

	public void RemoveLoadedAppId(long id)
	{
		if (_cache.LoadedAppIds.Remove(id))
		{
			Save();
		}
	}

	private void Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				_cache = JsonSerializer.Deserialize<CacheData>(File.ReadAllText(FilePath)) ?? new CacheData();
			}
		}
		catch
		{
			_cache = new CacheData();
		}
		if (_cache.OnboardingComplete)
		{
			return;
		}
		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey("Software\\DataJackUI");
			if (key?.GetValue("OnboardingComplete") is int val && val == 1)
			{
				_cache.OnboardingComplete = true;
			}
		}
		catch
		{
		}
	}

	private void Save()
	{
		lock (_gate)
		{
			SaveLocked();
		}
	}

	private void SaveLocked()
	{
		if (_cache.OpenSteamToolsInstalledVersion == null && _cache.OpenSteamToolsInstalledZipDigest == null && _cache.SteamApiRequestTimes.Count == 0 && _cache.DonatedAppIds.Count == 0 && _cache.HardwareAppIds.Count == 0 && _cache.HardwareAppIdsFetchedAtMs == 0L && _cache.LoadedAppIds.Count == 0 && !_cache.OnboardingComplete && _cache.DownloadHistory.Count == 0 && _cache.DepotDownloaderVersion == null && _cache.DepotDownloaderCheckedAtMs == 0L && _cache.SteamlessVersion == null && _cache.SteamlessCheckedAtMs == 0L && _cache.SteamAutoCrackVersion == null && _cache.SteamAutoCrackCheckedAtMs == 0)
		{
			try
			{
				if (File.Exists(FilePath))
				{
					File.Delete(FilePath);
				}
				return;
			}
			catch
			{
				return;
			}
		}
		Directory.CreateDirectory(Dir);
		string json = JsonSerializer.Serialize(_cache, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(TmpPath, json);
		File.Move(TmpPath, FilePath, overwrite: true);
	}
}
