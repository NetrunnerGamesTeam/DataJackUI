namespace DataJackUIGui.Services;

public readonly record struct ManifestInfo(long DepotId, bool FilenamesEncrypted, long SizeOnDisk, ulong GidManifest);
