using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class RyuuBranchManifest
{
	[JsonPropertyName("depots")]
	public Dictionary<string, string>? Depots { get; set; }

	[JsonPropertyName("files")]
	public List<string>? Files { get; set; }
}
