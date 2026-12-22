using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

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
