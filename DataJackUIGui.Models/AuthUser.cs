using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class AuthUser
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("email")]
	public string? Email { get; set; }

	[JsonPropertyName("user_metadata")]
	public UserMetadata? Metadata { get; set; }
}
