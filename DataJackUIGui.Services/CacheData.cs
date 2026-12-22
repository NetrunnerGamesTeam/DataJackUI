using System.Collections.Generic;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.Services;

public class CacheData
{
	public string? OpenSteamToolsInstalledVersion { get; set; }

	public string? OpenSteamToolsInstalledZipDigest { get; set; }

	public List<long> SteamApiRequestTimes { get; set; } = new List<long>();

	public List<string> DonatedAppIds { get; set; } = new List<string>();

	public List<long> HardwareAppIds { get; set; } = new List<long>();

	public long HardwareAppIdsFetchedAtMs { get; set; }

	public List<long> DenuvoActiveAppIds { get; set; } = new List<long>();

	public List<long> DenuvoRemovedAppIds { get; set; } = new List<long>();

	public long DenuvoAppIdsFetchedAtMs { get; set; }

	public List<long> LoadedAppIds { get; set; } = new List<long>();

	public bool OnboardingComplete { get; set; }

	public List<DownloadHistoryRecord> DownloadHistory { get; set; } = new List<DownloadHistoryRecord>();

	public string? DepotDownloaderVersion { get; set; }

	public long DepotDownloaderCheckedAtMs { get; set; }

	public string? SteamlessVersion { get; set; }

	public long SteamlessCheckedAtMs { get; set; }

	public string? SteamAutoCrackVersion { get; set; }

	public long SteamAutoCrackCheckedAtMs { get; set; }
}
