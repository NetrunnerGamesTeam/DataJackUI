using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class SupporterStatus
{
	[JsonPropertyName("isSupporter")]
	public bool IsSupporter { get; set; }
}
