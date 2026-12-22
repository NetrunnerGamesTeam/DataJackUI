using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class HubcapSingleUsage
{
	[JsonPropertyName("usage")]
	public int Usage { get; set; }

	[JsonPropertyName("limit")]
	public int Limit { get; set; }

	[JsonPropertyName("remaining")]
	public int Remaining { get; set; }
}
