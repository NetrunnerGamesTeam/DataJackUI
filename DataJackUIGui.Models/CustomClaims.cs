using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class CustomClaims
{
	[JsonPropertyName("global_name")]
	public string? GlobalName { get; set; }

	[JsonPropertyName("preferred_username")]
	public string? PreferredUsername { get; set; }
}
