using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using Microsoft.Win32;

namespace DataJackUIGui.Services;

public class SettingsService
{
	private const string ProfileRegistrySubKey = "Software\\DataJackUI";

	private const string RegCustomUsername = "CustomUsername";

	private const string RegCustomAvatar = "CustomAvatarPath";

	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");

	private static readonly string FilePath = Path.Combine(Dir, "settings.json");

	private AppSettings _settings = new AppSettings();

	private static readonly string TmpPath = FilePath + ".tmp";

	private static readonly string BakPath = FilePath + ".bak";

	private static readonly object _saveLock = new object();

	public string? SteamPathOverride
	{
		get
		{
			return _settings.SteamPathOverride;
		}
		set
		{
			_settings.SteamPathOverride = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? SelectedMode
	{
		get
		{
			return _settings.SelectedMode ?? "IceBreaker";
		}
		set
		{
			_settings.SelectedMode = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public bool AutoUpdateApps
	{
		get
		{
			return _settings.AutoUpdateApps ?? true;
		}
		set
		{
			_settings.AutoUpdateApps = value;
			Save();
		}
	}

	public bool DonateKeys
	{
		get
		{
			return _settings.DonateKeys == true;
		}
		set
		{
			_settings.DonateKeys = value;
			Save();
		}
	}

	public int ManagePageSize
	{
		get
		{
			return _settings.ManagePageSize ?? 24;
		}
		set
		{
			_settings.ManagePageSize = value;
			Save();
		}
	}

	public int FixesPageSize
	{
		get
		{
			return _settings.FixesPageSize ?? 24;
		}
		set
		{
			_settings.FixesPageSize = value;
			Save();
		}
	}

	public int BuildsPageSize
	{
		get
		{
			return _settings.BuildsPageSize ?? 10;
		}
		set
		{
			_settings.BuildsPageSize = value;
			Save();
		}
	}

	public int AddPageSize
	{
		get
		{
			return _settings.AddPageSize ?? 12;
		}
		set
		{
			_settings.AddPageSize = value;
			Save();
		}
	}

	public string? Language
	{
		get
		{
			return _settings.Language;
		}
		set
		{
			_settings.Language = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? SteamWebApiKey
	{
		get
		{
			return _settings.SteamWebApiKey;
		}
		set
		{
			_settings.SteamWebApiKey = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? ToolsPath
	{
		get
		{
			return _settings.ToolsPath;
		}
		set
		{
			_settings.ToolsPath = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? HubcapApiKey
	{
		get
		{
			return _settings.HubcapApiKey;
		}
		set
		{
			_settings.HubcapApiKey = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public bool StartWithWindows
	{
		get
		{
			return _settings.StartWithWindows == true;
		}
		set
		{
			_settings.StartWithWindows = value;
			Save();
		}
	}

	public bool MinimizeToTray
	{
		get
		{
			return _settings.MinimizeToTray == true;
		}
		set
		{
			_settings.MinimizeToTray = value;
			Save();
		}
	}

	public bool FastFetch
	{
		get
		{
			return _settings.FastFetch ?? true;
		}
		set
		{
			_settings.FastFetch = value;
			Save();
		}
	}

	public string DnsMode
	{
		get
		{
			return _settings.DnsMode ?? "Auto";
		}
		set
		{
			_settings.DnsMode = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string CloudSavesProvider
	{
		get
		{
			return _settings.CloudSavesProvider ?? "Local";
		}
		set
		{
			_settings.CloudSavesProvider = value;
			Save();
		}
	}

	public string? CloudSavesLocalPath
	{
		get
		{
			return _settings.CloudSavesLocalPath;
		}
		set
		{
			_settings.CloudSavesLocalPath = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string CloudSavesRcloneRemote
	{
		get
		{
			return _settings.CloudSavesRcloneRemote ?? "gdrive:DataJackUI_Saves";
		}
		set
		{
			_settings.CloudSavesRcloneRemote = value;
			Save();
		}
	}

	public string? CloudSavesRcloneExePath
	{
		get
		{
			return _settings.CloudSavesRcloneExePath;
		}
		set
		{
			_settings.CloudSavesRcloneExePath = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public bool CloudSavesAutoSync
	{
		get
		{
			return _settings.CloudSavesAutoSync == true;
		}
		set
		{
			_settings.CloudSavesAutoSync = value;
			Save();
		}
	}

	public string? CloudSavesGDriveAccount
	{
		get
		{
			return _settings.CloudSavesGDriveAccount;
		}
		set
		{
			_settings.CloudSavesGDriveAccount = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? CloudSavesOneDriveAccount
	{
		get
		{
			return _settings.CloudSavesOneDriveAccount;
		}
		set
		{
			_settings.CloudSavesOneDriveAccount = (string.IsNullOrWhiteSpace(value) ? null : value);
			Save();
		}
	}

	public string? CustomUsername
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(_settings.CustomUsername))
			{
				return _settings.CustomUsername;
			}
			return "anonymous";
		}
		set
		{
			string? normalized = ((string.IsNullOrWhiteSpace(value) || value.Trim().Equals("anonymous", StringComparison.OrdinalIgnoreCase)) ? null : value.Trim());
			if (!(_settings.CustomUsername == normalized))
			{
				_settings.CustomUsername = normalized;
				Save();
				this.CustomProfileChanged?.Invoke();
			}
		}
	}

	public string? CustomAvatarPath
	{
		get
		{
			return _settings.CustomAvatarPath;
		}
		set
		{
			string? normalized = (string.IsNullOrWhiteSpace(value) ? null : value.Trim());
			if (!(_settings.CustomAvatarPath == normalized))
			{
				_settings.CustomAvatarPath = normalized;
				Save();
				this.CustomProfileChanged?.Invoke();
			}
		}
	}

	public event Action? CustomProfileChanged;

	private void RestoreProfileFromRegistry()
	{
		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey("Software\\DataJackUI");
			if (key != null)
			{
				if (string.IsNullOrEmpty(_settings.CustomUsername) && key.GetValue("CustomUsername") is string regName && !string.IsNullOrWhiteSpace(regName))
				{
					_settings.CustomUsername = regName;
				}
				if (string.IsNullOrEmpty(_settings.CustomAvatarPath) && key.GetValue("CustomAvatarPath") is string regAvatar && !string.IsNullOrWhiteSpace(regAvatar))
				{
					_settings.CustomAvatarPath = regAvatar;
				}
			}
		}
		catch
		{
		}
	}

	private void BackupProfileToRegistry()
	{
		try
		{
			using RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\DataJackUI");
			if (key != null)
			{
				if (!string.IsNullOrEmpty(_settings.CustomUsername))
				{
					key.SetValue("CustomUsername", _settings.CustomUsername, RegistryValueKind.String);
				}
				else
				{
					key.DeleteValue("CustomUsername", throwOnMissingValue: false);
				}
				if (!string.IsNullOrEmpty(_settings.CustomAvatarPath))
				{
					key.SetValue("CustomAvatarPath", _settings.CustomAvatarPath, RegistryValueKind.String);
				}
				else
				{
					key.DeleteValue("CustomAvatarPath", throwOnMissingValue: false);
				}
			}
		}
		catch
		{
		}
	}

	public SettingsService()
	{
		Load();
	}

	private void Load()
	{
		if (!TryLoad(FilePath))
		{
			PreserveCorrupt(FilePath);
			if (!TryLoad(BakPath))
			{
				_settings = new AppSettings();
				RestoreProfileFromRegistry();
			}
		}
	}

	private bool TryLoad(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			AppSettings? loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));
			if (loaded != null)
			{
				_settings = loaded;
				RestoreProfileFromRegistry();
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static void PreserveCorrupt(string path)
	{
		try
		{
			if (File.Exists(path) && new FileInfo(path).Length > 0)
			{
				File.Move(path, path + ".corrupt", overwrite: true);
			}
		}
		catch
		{
		}
	}

	private static bool IsEmpty(AppSettings s)
	{
		if (s.SteamPathOverride != null)
		{
			return false;
		}
		if (s.SelectedMode != null)
		{
			return false;
		}
		if (s.AutoUpdateApps.HasValue)
		{
			return false;
		}
		if (s.DonateKeys.HasValue)
		{
			return false;
		}
		if (s.ManagePageSize.HasValue)
		{
			return false;
		}
		if (s.FixesPageSize.HasValue)
		{
			return false;
		}
		if (s.BuildsPageSize.HasValue)
		{
			return false;
		}
		if (s.Language != null)
		{
			return false;
		}
		if (s.HubcapApiKey != null)
		{
			return false;
		}
		if (s.StartWithWindows.HasValue)
		{
			return false;
		}
		if (s.MinimizeToTray.HasValue)
		{
			return false;
		}
		if (s.FastFetch.HasValue)
		{
			return false;
		}
		if (s.DnsMode != null)
		{
			return false;
		}
		List<long>? unlockedAppIds = s.UnlockedAppIds;
		if (unlockedAppIds != null && unlockedAppIds.Count > 0)
		{
			return false;
		}
		if (s.CustomUsername != null)
		{
			return false;
		}
		if (s.CustomAvatarPath != null)
		{
			return false;
		}
		return true;
	}

	public bool IsAppUnlocked(long appId)
	{
		return _settings.UnlockedAppIds?.Contains(appId) ?? false;
	}

	public void UnlockApp(long appId)
	{
		AppSettings settings = _settings;
		if (settings.UnlockedAppIds == null)
		{
			List<long> list = (settings.UnlockedAppIds = new List<long>());
		}
		if (!_settings.UnlockedAppIds!.Contains(appId))
		{
			_settings.UnlockedAppIds.Add(appId);
			Save();
		}
	}

	public void RelockApp(long appId)
	{
		List<long>? unlockedAppIds = _settings.UnlockedAppIds;
		if (unlockedAppIds != null && unlockedAppIds.Remove(appId))
		{
			Save();
		}
	}

	public string? GetCustomSavePath(long appId)
	{
		if (_settings.CustomSavePaths == null || !_settings.CustomSavePaths.TryGetValue(appId, out string? p))
		{
			return null;
		}
		return p;
	}

	public void SetCustomSavePath(long appId, string? path)
	{
		AppSettings settings = _settings;
		if (settings.CustomSavePaths == null)
		{
			Dictionary<long, string> dictionary = (settings.CustomSavePaths = new Dictionary<long, string>());
		}
		if (string.IsNullOrWhiteSpace(path))
		{
			_settings.CustomSavePaths!.Remove(appId);
		}
		else
		{
			_settings.CustomSavePaths![appId] = path;
		}
		Save();
	}

	private void Save()
	{
		lock (_saveLock)
		{
			if (IsEmpty(_settings))
			{
				string[] array = new string[3] { FilePath, BakPath, TmpPath };
				foreach (string p in array)
				{
					try
					{
						if (File.Exists(p))
						{
							File.Delete(p);
						}
					}
					catch
					{
					}
				}
				BackupProfileToRegistry();
				return;
			}
			Directory.CreateDirectory(Dir);
			string json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions
			{
				WriteIndented = true
			});
			for (int attempt = 0; attempt < 5; attempt++)
			{
				try
				{
					File.WriteAllText(TmpPath, json);
					try
					{
						if (File.Exists(FilePath))
						{
							File.Copy(FilePath, BakPath, overwrite: true);
						}
					}
					catch
					{
					}
					File.Move(TmpPath, FilePath, overwrite: true);
					BackupProfileToRegistry();
					break;
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
					if (attempt == 4)
					{
						break;
					}
					Thread.Sleep(50);
				}
			}
		}
	}
}
