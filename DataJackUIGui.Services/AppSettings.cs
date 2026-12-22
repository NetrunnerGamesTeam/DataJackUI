using System.Collections.Generic;

namespace DataJackUIGui.Services;

public class AppSettings
{
	public string? SteamPathOverride { get; set; }

	public string? SelectedMode { get; set; }

	public bool? AutoUpdateApps { get; set; }

	public bool? DonateKeys { get; set; }

	public int? ManagePageSize { get; set; }

	public int? FixesPageSize { get; set; }

	public int? BuildsPageSize { get; set; }

	public int? AddPageSize { get; set; }

	public string? Language { get; set; }

	public string? HubcapApiKey { get; set; }

	public bool? StartWithWindows { get; set; }

	public bool? MinimizeToTray { get; set; }

	public string? SteamWebApiKey { get; set; }

	public string? ToolsPath { get; set; }

	public bool? FastFetch { get; set; }

	public string? DnsMode { get; set; }

	public List<long>? UnlockedAppIds { get; set; }

	public string? CloudSavesProvider { get; set; }

	public string? CloudSavesLocalPath { get; set; }

	public string? CloudSavesRcloneRemote { get; set; }

	public string? CloudSavesRcloneExePath { get; set; }

	public bool? CloudSavesAutoSync { get; set; }

	public string? CloudSavesGDriveAccount { get; set; }

	public string? CloudSavesOneDriveAccount { get; set; }

	public Dictionary<long, string>? CustomSavePaths { get; set; }

	public string? CustomUsername { get; set; }

	public string? CustomAvatarPath { get; set; }
}
