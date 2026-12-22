namespace DataJackUIGui.Services;

public record LuaEntry(long Id, string? Key, string? ManifestId, string? CommentedManifestId, string? Comment)
{
	public bool HasKey => Key != null;

	public long? SizeOnDisk { get; init; }
}
