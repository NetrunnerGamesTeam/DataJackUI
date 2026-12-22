using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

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
