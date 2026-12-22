using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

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
