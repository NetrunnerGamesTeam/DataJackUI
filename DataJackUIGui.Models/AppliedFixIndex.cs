using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class AppliedFixIndex
{
	[JsonPropertyName("entries")]
	public List<AppliedFixIndexEntry> Entries { get; set; } = new List<AppliedFixIndexEntry>();
}
