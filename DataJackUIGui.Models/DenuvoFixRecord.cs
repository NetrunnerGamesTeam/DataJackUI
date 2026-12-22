using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class DenuvoFixRecord
{
	[JsonPropertyName("appId")]
	public long AppId { get; set; }

	[JsonPropertyName("fixId")]
	public string FixId { get; set; } = "";

	[JsonPropertyName("appliedAt")]
	public string AppliedAt { get; set; } = "";

	[JsonPropertyName("files")]
	public List<DenuvoFixRecordEntry> Files { get; set; } = new List<DenuvoFixRecordEntry>();
}
