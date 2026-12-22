namespace DataJackUIGui.Services;

public record DepotSelection(long DepotId, string? ManifestId, string? ManifestPath, long Size)
{
	public long? FromAppId { get; init; }
}
