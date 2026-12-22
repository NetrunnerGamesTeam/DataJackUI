using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class RyuuDlcInfo
{
	[JsonPropertyName("appid")]
	public long AppId { get; set; }

	[JsonPropertyName("name")]
	public string? Name { get; set; }

	[JsonPropertyName("in_lua")]
	public bool InLua { get; set; }

	[JsonPropertyName("has_depots")]
	public bool HasDepots { get; set; }

	[JsonPropertyName("oslist")]
	public List<string>? OsList { get; set; }
}
