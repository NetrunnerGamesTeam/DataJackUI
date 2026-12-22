using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class ApiError
{
	[JsonPropertyName("error")]
	public string? Error { get; set; }
}
