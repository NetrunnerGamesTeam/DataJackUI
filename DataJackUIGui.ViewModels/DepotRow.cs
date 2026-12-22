using System;
using DataJackUIGui.Resources;

namespace DataJackUIGui.ViewModels;

public record DepotRow(long Id, string Title, string Meta, bool IsDlc, bool IsShared, string SteamDbUrl, string? ManifestId, string? CommentedManifestId, string? PublicManifestId, bool IsInLua = false, bool IsEnabled = false, bool CanToggle = false, bool IsBaseApp = false)
{
	public bool IsLocked => ManifestId != null;

	public bool CanLock
	{
		get
		{
			if (CanToggle)
			{
				if (ManifestId == null)
				{
					return CommentedManifestId != null;
				}
				return true;
			}
			return false;
		}
	}

	public bool CanEnable
	{
		get
		{
			if (CanToggle)
			{
				return !IsBaseApp;
			}
			return false;
		}
	}

	public long ToggleId { get; init; }

	public long Size { get; init; }

	public string? Os { get; init; }

	public string? Language { get; init; }

	public long? FromAppId { get; init; }

	public long LuaSize { get; init; }

	public string? ManifestLabel
	{
		get
		{
			if (ManifestId == null)
			{
				if (CommentedManifestId == null)
				{
					return null;
				}
				return string.Format(Strings.Builds_Manifest, CommentedManifestId) + "  ·  " + Strings.Builds_PinDisabled;
			}
			return string.Format(Strings.Builds_Manifest, ManifestId);
		}
	}

	public bool HasManifest => ManifestLabel != null;

	public bool IsPinActive => ManifestId != null;

	public string? OutdatedLabel
	{
		get
		{
			if (ManifestId == null || PublicManifestId == null || !(ManifestId != PublicManifestId))
			{
				return null;
			}
			return string.Format(Strings.Builds_ManifestLatest, PublicManifestId);
		}
	}

	public bool IsOutdated => OutdatedLabel != null;

	public bool Matches(string query)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return true;
		}
		string q = query.Trim();
		if (!Has(Title) && !Has(Meta) && !Has(Id.ToString()) && !Has(ToggleId.ToString()) && !Has(ManifestId) && !Has(CommentedManifestId) && (!IsDlc || !Has("DLC")))
		{
			if (IsShared)
			{
				return Has(Strings.Confirm_Shared);
			}
			return false;
		}
		return true;
		bool Has(string? s)
		{
			return s?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false;
		}
	}
}
