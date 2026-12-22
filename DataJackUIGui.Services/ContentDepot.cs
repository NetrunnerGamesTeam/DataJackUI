namespace DataJackUIGui.Services;

public record ContentDepot(long Id, long Size, long? DlcAppId, bool IsShared, string? Os, string? Language, string? PublicManifestId = null)
{
	public bool IsDlc => DlcAppId.HasValue;

	public long? FromAppId { get; init; }
}
