using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public sealed class GithubAsset
{
	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("browser_download_url")]
	public string DownloadUrl { get; set; } = "";

	[JsonPropertyName("digest")]
	public string? Digest { get; set; }

	[JsonPropertyName("size")]
	public long Size { get; set; }
}
