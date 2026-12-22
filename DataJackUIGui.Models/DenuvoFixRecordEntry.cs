using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class DenuvoFixRecordEntry
{
	[JsonPropertyName("relativePath")]
	public string RelativePath { get; set; } = "";

	[JsonPropertyName("action")]
	public string Action { get; set; } = "";

	[JsonPropertyName("backupPath")]
	public string? BackupPath { get; set; }

	[JsonPropertyName("hashAfter")]
	public string? HashAfter { get; set; }

	[JsonPropertyName("hashBefore")]
	public string? HashBefore { get; set; }
}
