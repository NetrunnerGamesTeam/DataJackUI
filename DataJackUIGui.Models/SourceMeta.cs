using System;
using System.Collections.Generic;

namespace DataJackUIGui.Models;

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
