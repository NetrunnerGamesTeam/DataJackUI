using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class DenuvoDownloadResponse
{
	[JsonPropertyName("url")]
	public string Url { get; set; } = "";
}
