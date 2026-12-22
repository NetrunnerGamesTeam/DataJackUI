using System;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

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
