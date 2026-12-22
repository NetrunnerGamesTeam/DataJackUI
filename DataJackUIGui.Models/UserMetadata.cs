using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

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
