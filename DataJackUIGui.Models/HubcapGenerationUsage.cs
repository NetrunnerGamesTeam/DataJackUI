using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class HubcapGenerationUsage
{
	[JsonPropertyName("single")]
	public HubcapSingleUsage? Single { get; set; }

	[JsonPropertyName("steam_service_ready")]
	public bool SteamServiceReady { get; set; } = true;
}
