using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Threading;
using System;
using Wpf.Ui.Controls;

namespace DataJackUIGui.Models;

// --- AllowedAppIdsConverter.cs ---
public class AllowedAppIdsConverter : JsonConverter<List<long>>
{
	public override List<long> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		List<long> list = new List<long>();
		if (reader.TokenType != JsonTokenType.StartArray)
		{
			return list;
		}
		while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
		{
			long parsedNum;
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var num))
			{
				list.Add(num);
			}
			else if (reader.TokenType == JsonTokenType.String && long.TryParse(reader.GetString(), out parsedNum))
			{
				list.Add(parsedNum);
			}
		}
		return list;
	}

	public override void Write(Utf8JsonWriter writer, List<long> value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (long id in value)
		{
			writer.WriteNumberValue(id);
		}
		writer.WriteEndArray();
	}
}

// --- ApiError.cs ---
public class ApiError
{
	[JsonPropertyName("error")]
	public string? Error { get; set; }
}

// --- AppliedFixIndex.cs ---
public class AppliedFixIndex
{
	[JsonPropertyName("entries")]
	public List<AppliedFixIndexEntry> Entries { get; set; } = new List<AppliedFixIndexEntry>();
}

// --- AppliedFixIndexEntry.cs ---
public class AppliedFixIndexEntry
{
	[JsonPropertyName("appId")]
	public long AppId { get; set; }

	[JsonPropertyName("fixId")]
	public string FixId { get; set; } = "";

	[JsonPropertyName("gameName")]
	public string GameName { get; set; } = "";

	[JsonPropertyName("installDir")]
	public string InstallDir { get; set; } = "";

	[JsonPropertyName("appliedAt")]
	public string AppliedAt { get; set; } = "";

	[JsonPropertyName("fileCount")]
	public int FileCount { get; set; }
}

// --- AuthSession.cs ---
public class AuthSession
{
	[JsonPropertyName("access_token")]
	public string AccessToken { get; set; } = "";

	[JsonPropertyName("refresh_token")]
	public string RefreshToken { get; set; } = "";

	[JsonPropertyName("expires_in")]
	public int ExpiresIn { get; set; }

	[JsonPropertyName("user")]
	public AuthUser? User { get; set; }
}

// --- AuthUser.cs ---
public class AuthUser
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("email")]
	public string? Email { get; set; }

	[JsonPropertyName("user_metadata")]
	public UserMetadata? Metadata { get; set; }
}

// --- CloudProviderOption.cs ---
public class CloudProviderOption
{
	public string Key { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public SymbolRegular Icon { get; set; } = SymbolRegular.Cloud24;

	public string Description { get; set; } = "";

	public bool IsEnabled { get; set; } = true;

	public override string ToString()
	{
		return DisplayName;
	}
}

// --- CustomClaims.cs ---
public class CustomClaims
{
	[JsonPropertyName("global_name")]
	public string? GlobalName { get; set; }

	[JsonPropertyName("preferred_username")]
	public string? PreferredUsername { get; set; }
}

// --- DenuvoDownloadResponse.cs ---
public class DenuvoDownloadResponse
{
	[JsonPropertyName("url")]
	public string Url { get; set; } = "";
}

// --- DenuvoFix.cs ---
public class DenuvoFix
{
	private bool _hasManifest;

	private bool _hasFix = true;

	private string? _manifestFilename;

	private string? _fixFilename;

	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("title")]
	public string Title { get; set; } = "";

	[JsonPropertyName("description")]
	public string? Description { get; set; }

	[JsonPropertyName("tags")]
	public List<DenuvoTag> Tags { get; set; } = new List<DenuvoTag>();

	[JsonPropertyName("hasManifest")]
	public bool HasManifest
	{
		get
		{
			return _hasManifest;
		}
		set
		{
			_hasManifest = value;
		}
	}

	[JsonPropertyName("has_manifest")]
	public bool HasManifestSnake
	{
		set
		{
			_hasManifest = value;
		}
	}

	[JsonPropertyName("hasFix")]
	public bool HasFix
	{
		get
		{
			return _hasFix;
		}
		set
		{
			_hasFix = value;
		}
	}

	[JsonPropertyName("has_fix")]
	public bool HasFixSnake
	{
		set
		{
			_hasFix = value;
		}
	}

	[JsonPropertyName("manifestFilename")]
	public string? ManifestFilename
	{
		get
		{
			return _manifestFilename;
		}
		set
		{
			_manifestFilename = value;
		}
	}

	[JsonPropertyName("manifest_filename")]
	public string? ManifestFilenameSnake
	{
		set
		{
			_manifestFilename = value;
		}
	}

	[JsonPropertyName("fixFilename")]
	public string? FixFilename
	{
		get
		{
			return _fixFilename;
		}
		set
		{
			_fixFilename = value;
		}
	}

	[JsonPropertyName("fix_filename")]
	public string? FixFilenameSnake
	{
		set
		{
			_fixFilename = value;
		}
	}

	[JsonPropertyName("file_size")]
	public long? FileSize { get; set; }

	[JsonPropertyName("fileSize")]
	public long? FileSizeCamel
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("size_bytes")]
	public long? SizeBytes
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("bytes")]
	public long? Bytes
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("size")]
	public JsonElement? SizeRaw
	{
		set
		{
			if (!value.HasValue)
			{
				return;
			}
			JsonElement elem = value.GetValueOrDefault();
			if (elem.ValueKind == JsonValueKind.Number && elem.TryGetInt64(out var l))
			{
				FileSize = l;
			}
			else if (elem.ValueKind == JsonValueKind.String)
			{
				string s = elem.GetString() ?? "";
				if (long.TryParse(s, out var parsedL))
				{
					FileSize = parsedL;
				}
				else if (!string.IsNullOrWhiteSpace(s))
				{
					SizeStr = s;
				}
			}
		}
	}

	[JsonPropertyName("size_str")]
	public string? SizeStr { get; set; }

	[JsonPropertyName("sizeStr")]
	public string? SizeStrCamel
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("size_formatted")]
	public string? SizeFormatted
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("formatted_size")]
	public string? FormattedSize
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("download_url")]
	public string? DownloadUrl { get; set; }

	[JsonPropertyName("downloadUrl")]
	public string? DownloadUrlCamel
	{
		set
		{
			DownloadUrl = value;
		}
	}

	[JsonPropertyName("notes")]
	public string? Notes { get; set; }

	[JsonPropertyName("notes_en")]
	public string? NotesEn
	{
		set
		{
			Notes = value;
		}
	}

	[JsonPropertyName("createdAt")]
	public string? CreatedAt { get; set; }

	[JsonPropertyName("created_at")]
	public string? CreatedAtSnake
	{
		set
		{
			CreatedAt = value;
		}
	}
}

// --- DenuvoFixRecord.cs ---
public class DenuvoFixRecord
{
	[JsonPropertyName("appId")]
	public long AppId { get; set; }

	[JsonPropertyName("fixId")]
	public string FixId { get; set; } = "";

	[JsonPropertyName("appliedAt")]
	public string AppliedAt { get; set; } = "";

	[JsonPropertyName("files")]
	public List<DenuvoFixRecordEntry> Files { get; set; } = new List<DenuvoFixRecordEntry>();
}

// --- DenuvoFixRecordEntry.cs ---
public class DenuvoFixRecordEntry
{
	[JsonPropertyName("relativePath")]
	public string RelativePath { get; set; } = "";

	[JsonPropertyName("action")]
	public string Action { get; set; } = "";

	[JsonPropertyName("backupPath")]
	public string? BackupPath { get; set; }

	[JsonPropertyName("hashAfter")]
	public string? HashAfter { get; set; }

	[JsonPropertyName("hashBefore")]
	public string? HashBefore { get; set; }
}

// --- DenuvoFixesResponse.cs ---
public class DenuvoFixesResponse
{
	[JsonPropertyName("appid")]
	public string AppId { get; set; } = "";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("header_image")]
	public string? HeaderImage { get; set; }

	[JsonPropertyName("fixes")]
	public List<DenuvoFix> Fixes { get; set; } = new List<DenuvoFix>();
}

// --- DenuvoGameListing.cs ---
public class DenuvoGameListing
{
	private int _fixCount;

	[JsonPropertyName("size_str")]
	public string? SizeStr { get; set; }

	[JsonPropertyName("sizeStr")]
	public string? SizeStrCamel
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("fix_id")]
	public string? FixId { get; set; }

	[JsonPropertyName("fixId")]
	public string? FixIdCamel
	{
		set
		{
			FixId = value;
		}
	}

	[JsonPropertyName("appid")]
	public string AppId { get; set; } = "";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("header_image")]
	public string? HeaderImage { get; set; }

	[JsonPropertyName("online_url")]
	public string? OnlineUrl { get; set; }

	[JsonPropertyName("fixCount")]
	public int FixCount
	{
		get
		{
			if (_fixCount <= 0)
			{
				return 1;
			}
			return _fixCount;
		}
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("fix_count")]
	public int FixCountAlt1
	{
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("fixes_count")]
	public int FixCountAlt2
	{
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("tags")]
	public List<DenuvoTag> Tags { get; set; } = new List<DenuvoTag>();
}

// --- DenuvoListingsResponse.cs ---
public class DenuvoListingsResponse
{
	[JsonPropertyName("games")]
	public List<DenuvoGameListing> Games { get; set; } = new List<DenuvoGameListing>();

	[JsonPropertyName("tags")]
	public List<DenuvoTag> Tags { get; set; } = new List<DenuvoTag>();
}

// --- DenuvoTag.cs ---
public class DenuvoTag
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("slug")]
	public string Slug { get; set; } = "";

	[JsonPropertyName("color")]
	public string? Color { get; set; }
}

// --- DlcDepot.cs ---
public class DlcDepot
{
	[JsonPropertyName("depotId")]
	public string DepotId { get; set; } = "";

	[JsonPropertyName("language")]
	public string? Language { get; set; }

	[JsonPropertyName("oslist")]
	public string? OsList { get; set; }

	[JsonPropertyName("included")]
	public bool Included { get; set; }

	[JsonIgnore]
	public string Meta
	{
		get
		{
			List<string> parts = new List<string> { Language ?? "default" };
			if (!string.IsNullOrEmpty(OsList))
			{
				parts.Add(OsList);
			}
			return string.Join(" · ", parts);
		}
	}
}

// --- DlcInfo.cs ---
public class DlcInfo
{
	[JsonPropertyName("appid")]
	public string AppId { get; set; } = "";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("type")]
	public string Type { get; set; } = "";

	[JsonPropertyName("depotCount")]
	public int DepotCount { get; set; }

	[JsonPropertyName("haveCount")]
	public int HaveCount { get; set; }

	[JsonPropertyName("missingCount")]
	public int MissingCount { get; set; }

	[JsonPropertyName("depots")]
	public List<DlcDepot> Depots { get; set; } = new List<DlcDepot>();
}

// --- GameDetails.cs ---
public class GameDetails
{
	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("appid")]
	public long AppId { get; set; }

	[JsonPropertyName("type")]
	public string Type { get; set; } = "";

	[JsonPropertyName("baseAppId")]
	public string? BaseAppId { get; set; }

	[JsonPropertyName("genres")]
	public List<string> Genres { get; set; } = new List<string>();

	[JsonPropertyName("headerImage")]
	public string? HeaderImage { get; set; }

	[JsonPropertyName("releaseDate")]
	public string? ReleaseDate { get; set; }

	[JsonPropertyName("drmNotice")]
	public string? DrmNotice { get; set; }

	[JsonPropertyName("isDelisted")]
	public bool IsDelisted { get; set; }

	[JsonIgnore]
	public bool IsDlc => string.Equals(Type, "dlc", StringComparison.OrdinalIgnoreCase);

	[JsonIgnore]
	public bool HasDenuvo
	{
		get
		{
			if (!string.IsNullOrEmpty(DrmNotice))
			{
				return DrmNotice.Contains("Denuvo", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}
}

// --- GameUpdateCheckResult.cs ---
public record GameUpdateCheckResult(bool HasUpdate, bool RyuuHasNewManifests, IReadOnlyDictionary<long, string> OutdatedDepots, IReadOnlyDictionary<string, string> LatestSteamDepots, IReadOnlyList<string> RyuuDatabaseFiles, IReadOnlyList<RyuuDlcInfo> DlcInLua);

// --- GithubAsset.cs ---
public sealed class GithubAsset
{
	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("browser_download_url")]
	public string DownloadUrl { get; set; } = "";

	[JsonPropertyName("digest")]
	public string? Digest { get; set; }

	[JsonPropertyName("size")]
	public long Size { get; set; }
}

// --- GithubRelease.cs ---
public sealed class GithubRelease
{
	[JsonPropertyName("tag_name")]
	public string TagName { get; set; } = "";

	[JsonPropertyName("published_at")]
	public DateTimeOffset? PublishedAt { get; set; }

	[JsonPropertyName("assets")]
	public List<GithubAsset> Assets { get; set; } = new List<GithubAsset>();
}

// --- HubcapGenerationUsage.cs ---
public class HubcapGenerationUsage
{
	[JsonPropertyName("single")]
	public HubcapSingleUsage? Single { get; set; }

	[JsonPropertyName("steam_service_ready")]
	public bool SteamServiceReady { get; set; } = true;
}

// --- HubcapManifestStatus.cs ---
public class HubcapManifestStatus
{
	[JsonPropertyName("status")]
	public string Status { get; set; } = "";

	[JsonPropertyName("manifest_file_exists")]
	public bool ManifestFileExists { get; set; }
}

// --- HubcapSingleUsage.cs ---
public class HubcapSingleUsage
{
	[JsonPropertyName("usage")]
	public int Usage { get; set; }

	[JsonPropertyName("limit")]
	public int Limit { get; set; }

	[JsonPropertyName("remaining")]
	public int Remaining { get; set; }
}

// --- HubcapStats.cs ---
public class HubcapStats
{
	[JsonPropertyName("user_id")]
	public string UserId { get; set; } = "";

	[JsonPropertyName("daily_usage")]
	public int DailyUsage { get; set; }

	[JsonPropertyName("daily_limit")]
	public int DailyLimit { get; set; }

	[JsonPropertyName("can_make_requests")]
	public bool CanMakeRequests { get; set; }

	[JsonPropertyName("api_key_expires_at")]
	public string? ApiKeyExpiresAt { get; set; }
}

// --- ModeDefinition.cs ---
public sealed record ModeDefinition(UnlockerMode Mode, string DisplayName, string Description, ModeKind Kind, string Owner, string Repo, string? FixedTag, string[] PlaceFiles, string? ZipAssetPattern, string? UpdateManifestUrl = null, string? HiddenUnlessFile = null);

// --- ModeInstallResult.cs ---
public sealed record ModeInstallResult(bool Success, string? Error, IReadOnlyList<string> Failed)
{
	public static ModeInstallResult Ok()
	{
		return new ModeInstallResult(Success: true, null, Array.Empty<string>());
	}

	public static ModeInstallResult Fail(string error)
	{
		return new ModeInstallResult(Success: false, error, Array.Empty<string>());
	}
}

// --- ModeKind.cs ---
public enum ModeKind
{
	Zip,
	Manual
}

// --- ModeState.cs ---
public sealed record ModeState(UnlockerMode Mode, ModeStatus Status, bool IsActive, string? LatestVersion);

// --- ModeStatus.cs ---
public enum ModeStatus
{
	Unknown,
	NotInstalled,
	UpToDate,
	UpdateAvailable
}

// --- PopularHeroGame.cs ---
public class PopularHeroGame : ObservableObject
{
	private string? _localHero;

	public long AppId { get; set; }

	public string Name { get; set; } = "";

	public int Rank { get; set; }

	public int PeakInGame { get; set; }

	public string HeroImage { get; set; } = "";

	public string? LocalHero
	{
		get
		{
			return _localHero;
		}
		set
		{
			if (SetProperty(ref _localHero, value, "LocalHero"))
			{
				OnPropertyChanged("DisplayHeroImage");
			}
		}
	}

	public string DisplayHeroImage
	{
		get
		{
			if (string.IsNullOrEmpty(LocalHero))
			{
				return HeroImage;
			}
			return LocalHero;
		}
	}

	public string FormattedPlayers => $"{PeakInGame:N0} playing";
}

// --- RyuuBranchManifest.cs ---
public class RyuuBranchManifest
{
	[JsonPropertyName("depots")]
	public Dictionary<string, string>? Depots { get; set; }

	[JsonPropertyName("files")]
	public List<string>? Files { get; set; }
}

// --- RyuuDlcInfo.cs ---
public class RyuuDlcInfo
{
	[JsonPropertyName("appid")]
	public long AppId { get; set; }

	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("in_lua")]
	public bool InLua { get; set; }

	[JsonPropertyName("has_depots")]
	public bool HasDepots { get; set; }

	[JsonPropertyName("oslist")]
	public List<string>? OsList { get; set; }
}

// --- RyuuManifestInfo.cs ---
public class RyuuManifestInfo
{
	[JsonPropertyName("app_id")]
	public string? AppId { get; set; }

	[JsonPropertyName("available_branches")]
	public List<string>? AvailableBranches { get; set; }

	[JsonPropertyName("default_branch")]
	public string? DefaultBranch { get; set; }

	[JsonPropertyName("branch_manifests")]
	public Dictionary<string, RyuuBranchManifest>? BranchManifests { get; set; }

	[JsonPropertyName("depot_dlc_map")]
	public Dictionary<string, string>? DepotDlcMap { get; set; }

	[JsonPropertyName("depot_oslist_map")]
	public Dictionary<string, string>? DepotOslistMap { get; set; }

	[JsonPropertyName("dlc")]
	public List<RyuuDlcInfo>? Dlc { get; set; }

	[JsonPropertyName("local_branches")]
	public List<string>? LocalBranches { get; set; }

	[JsonPropertyName("timestamp")]
	public string? Timestamp { get; set; }

	[JsonPropertyName("workshop_depot")]
	public int WorkshopDepot { get; set; }

	[JsonPropertyName("workshop_in_lua")]
	public bool WorkshopInLua { get; set; }

	[JsonPropertyName("status")]
	public string? Status { get; set; }

	[JsonIgnore]
	public bool IsAvailable
	{
		get
		{
			if (!string.Equals(Status, "warming", StringComparison.OrdinalIgnoreCase) && BranchManifests != null)
			{
				return BranchManifests.Count > 0;
			}
			return false;
		}
	}

	[JsonIgnore]
	public IReadOnlyDictionary<string, string> LatestSteamDepots
	{
		get
		{
			if (BranchManifests != null && BranchManifests.TryGetValue(DefaultBranch ?? "public", out RyuuBranchManifest? b) && b.Depots != null)
			{
				return b.Depots;
			}
			return new Dictionary<string, string>();
		}
	}

	[JsonIgnore]
	public IReadOnlyList<string> DatabaseFiles
	{
		get
		{
			if (BranchManifests != null && BranchManifests.TryGetValue(DefaultBranch ?? "public", out RyuuBranchManifest? b) && b.Files != null)
			{
				return b.Files;
			}
			return Array.Empty<string>();
		}
	}
}

// --- SourceMeta.cs ---
public static class SourceMeta
{
	public record Meta(string? DisplayName = null, string? DiscordUrl = null, bool RequiresUserKey = false);

	public static readonly Dictionary<string, Meta> All = new Dictionary<string, Meta>
	{
		["DepotBox"] = new Meta("DepotBox", "https://depotbox.lol"),
		["Ryuu"] = new Meta(null, "https://discord.gg/manifests"),
		["TwentyTwo Cloud"] = new Meta(null, "https://discord.gg/RrukXPyv5b"),
		["Sushi"] = new Meta(null, "https://discord.gg/hMdv5dQhcN"),
		["Skyflare"] = new Meta(null, "https://github.com/skyflarefox"),
		["Sadie (Morrenus)"] = new Meta("Sadie (Hubcap)", "https://discord.gg/hubcapsmanifest", RequiresUserKey: true)
	};

	public static int GetPriority(string name)
	{
		if (string.Equals(name, "DepotBox", StringComparison.OrdinalIgnoreCase))
		{
			return 100;
		}
		if (string.Equals(name, "Ryuu", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Ryuu", StringComparison.OrdinalIgnoreCase))
		{
			return 90;
		}
		if (Get(name).RequiresUserKey)
		{
			return 10;
		}
		return 50;
	}

	public static Meta Get(string name)
	{
		if (!All.TryGetValue(name, out Meta? m))
		{
			return new Meta();
		}
		return m;
	}
}

// --- StandardUsage.cs ---
public record StandardUsage(int Used, int Limit);

// --- SteamFeaturedCategory.cs ---
public class SteamFeaturedCategory
{
	[JsonPropertyName("items")]
	public List<SteamFeaturedItem> Items { get; set; } = new List<SteamFeaturedItem>();
}

// --- SteamFeaturedItem.cs ---
public class SteamFeaturedItem
{
	[JsonPropertyName("id")]
	public long Id { get; set; }

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("large_capsule_image")]
	public string? LargeCapsuleImage { get; set; }

	[JsonPropertyName("type")]
	public int Type { get; set; }
}

// --- SteamFeaturedResponse.cs ---
public class SteamFeaturedResponse
{
	[JsonPropertyName("top_sellers")]
	public SteamFeaturedCategory? TopSellers { get; set; }

	[JsonPropertyName("new_releases")]
	public SteamFeaturedCategory? NewReleases { get; set; }
}

// --- SteamSearchResult.cs ---
public class SteamSearchResult
{
	public long AppId { get; set; }

	public string Name { get; set; } = "";

	public string? Icon { get; set; }

	public bool IsDelisted { get; set; }
}

// --- SteamStoreItem.cs ---
public class SteamStoreItem
{
	[JsonPropertyName("id")]
	public long Id { get; set; }

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("tiny_image")]
	public string? TinyImage { get; set; }
}

// --- SteamStoreSearchResponse.cs ---
public class SteamStoreSearchResponse
{
	[JsonPropertyName("items")]
	public List<SteamStoreItem> Items { get; set; } = new List<SteamStoreItem>();
}

// --- StoreBrowseItem.cs ---
public class StoreBrowseItem
{
	public long AppId { get; set; }

	public string Name { get; set; } = "";

	public string? CoverUrl { get; set; }
}

// --- StoredAuth.cs ---
public class StoredAuth
{
	public string RefreshToken { get; set; } = "";

	public string AccessToken { get; set; } = "";

	public DateTimeOffset ExpiresAt { get; set; }

	public string? Username { get; set; }

	public string? UserId { get; set; }

	public string? AvatarUrl { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? DiscordId { get; set; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public string? Provider { get; set; }
}

// --- SupporterStatus.cs ---
public class SupporterStatus
{
	[JsonPropertyName("isSupporter")]
	public bool IsSupporter { get; set; }
}

// --- ToastItem.cs ---
public class ToastItem : ObservableObject
{
	public string Id { get; } = Guid.NewGuid().ToString("N");

	public string Title { get; set; } = "";

	public string Message { get; set; } = "";

	public bool IsError { get; set; }

	public string? ActionLabel { get; set; }

	public Action? OnAction { get; set; }

	public bool HasAction => !string.IsNullOrEmpty(ActionLabel);

	public Brush AccentBrush => new SolidColorBrush(IsError ? Color.FromRgb(248, 113, 113) : Color.FromRgb(6, 182, 212));

	public Brush BadgeBrush => new SolidColorBrush(IsError ? Color.FromArgb(40, 248, 113, 113) : Color.FromArgb(40, 6, 182, 212));

	public SymbolRegular Icon
	{
		get
		{
			if (!IsError)
			{
				if (!HasAction)
				{
					return SymbolRegular.Info24;
				}
				return SymbolRegular.ArrowSync24;
			}
			return SymbolRegular.ErrorCircle24;
		}
	}

	public IRelayCommand? DismissCommand { get; set; }

	public IRelayCommand? ActionCommand { get; set; }

	internal DispatcherTimer? Timer { get; set; }
}

// --- UnlockerMode.cs ---
public enum UnlockerMode
{
	IceBreaker,
	Ost
}

// --- UpdateManifest.cs ---
public sealed record UpdateManifest(string Version, string File, string Sha256);

// --- UserEntitlement.cs ---
public record UserEntitlement
{
	[JsonPropertyName("discord_id")]
	public string DiscordId { get; init; } = "";

	[JsonPropertyName("ip_address")]
	public string IpAddress { get; init; } = "";

	[JsonPropertyName("is_banned")]
	public bool IsBanned { get; init; }

	[JsonPropertyName("is_owner")]
	public bool IsOwner { get; init; }

	[JsonPropertyName("tier")]
	public string Tier { get; init; } = "single";

	[JsonPropertyName("allowed_appids")]
	[JsonConverter(typeof(AllowedAppIdsConverter))]
	public List<long> AllowedAppIds { get; init; } = new List<long>();

	[JsonPropertyName("guild_ids")]
	public List<string> GuildIds { get; init; } = new List<string>();

	public bool EffectiveIsOwner
	{
		get
		{
			if (!IsOwner)
			{
				return AppConfig.IsOwnerDiscordId(DiscordId);
			}
			return true;
		}
	}

	public bool IsLifetimePremium
	{
		get
		{
			if (!EffectiveIsOwner && !Tier.Equals("premium", StringComparison.OrdinalIgnoreCase))
			{
				return Tier.Equals("owner", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
	}

	public bool IsSingleTitle
	{
		get
		{
			if (!IsLifetimePremium)
			{
				return Tier.Equals("single", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}

	public bool IsInServer(string serverId)
	{
		if (!EffectiveIsOwner && !string.IsNullOrEmpty(serverId))
		{
			return GuildIds.Contains(serverId);
		}
		return true;
	}

	public bool IsAppAllowed(long appid)
	{
		if (IsBanned)
		{
			return false;
		}
		if (IsLifetimePremium)
		{
			return true;
		}
		return AllowedAppIds.Contains(appid);
	}
}

// --- UserMetadata.cs ---
public class UserMetadata
{
	[JsonPropertyName("full_name")]
	public string? FullName { get; set; }

	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("user_name")]
	public string? UserName { get; set; }

	[JsonPropertyName("avatar_url")]
	public string? AvatarUrl { get; set; }

	[JsonPropertyName("provider_id")]
	public string? ProviderId { get; set; }

	[JsonPropertyName("sub")]
	public string? Sub { get; set; }

	[JsonPropertyName("custom_claims")]
	public CustomClaims? CustomClaims { get; set; }
}
