using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Serialization;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services;

public record LuaVariant(string Hash, string Kind, string? BuildId, string? Label, DateTime CapturedAt, string? Source, IReadOnlyDictionary<string, string> ManifestIds, int DepotCount, int DlcCount)
{
	[JsonIgnore]
	public bool IsPinned => ManifestIds.Count > 0;

	[JsonIgnore]
	public string DisplayLabel
	{
		get
		{
			if (string.IsNullOrWhiteSpace(Label))
			{
				if (BuildId == null)
				{
					if (!(Kind == "default"))
					{
						return string.Format(Strings.Builds_Variant_Preset, CapturedAt.ToString("MMM d", CultureInfo.CurrentCulture));
					}
					return Strings.Builds_Variant_Default;
				}
				return string.Format(Strings.Builds_Variant_Build, BuildId);
			}
			return Label;
		}
	}
}
