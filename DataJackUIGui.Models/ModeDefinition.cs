namespace DataJackUIGui.Models;

public sealed record ModeDefinition(UnlockerMode Mode, string DisplayName, string Description, ModeKind Kind, string Owner, string Repo, string? FixedTag, string[] PlaceFiles, string? ZipAssetPattern, string? UpdateManifestUrl = null, string? HiddenUnlessFile = null);
