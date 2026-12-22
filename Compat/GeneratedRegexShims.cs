using System.Text.RegularExpressions;

namespace System.Text.RegularExpressions.Generated;

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__ProgressRegex_0
{
    public static readonly Regex Instance = new(@"^\s*([0-9]+(?:\.[0-9]+)?)%\s+(.+)$", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AppIdRegex_1
{
    public static readonly Regex Instance = new(@"^\d{1,10}$", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__KeyRegex_2
{
    public static readonly Regex Instance = new(@"^[a-zA-Z0-9]{64}$", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__UserBlock_3
{
    public static readonly Regex Instance = new(@"""(\d{17})""\s*\{([^}]*)\}", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__Pair_4
{
    public static readonly Regex Instance = new(@"""(\w+)""\s*""([^""]*)""", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AddAppIdRegex_5
{
    public static readonly Regex Instance = new(@"addappid\s*\(\s*(\d+)(?:\s*,\s*(\d+)\s*,\s*""([^""]*)"")?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SetManifestRegex_6
{
    public static readonly Regex Instance = new(@"setManifestid\s*\(\s*(\d+)\s*,\s*""(\d+)""\s*(?:,\s*(\d+))?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__CommentTailRegex_7
{
    public static readonly Regex Instance = new(@"\s*\(\d+\)\s*\S*\s*$", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__BuildIdRegex_8
{
    public static readonly Regex Instance = new(@"^\s*\d+_(\d+)\s*$", RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SetManifestLineRegex_9
{
    public static readonly Regex Instance = new(@"^(\s*)(setManifestid\s*\()", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__PathRegex_10
{
    public static readonly Regex Instance = new(@"""path""\s*""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__InstallDirRegex_11
{
    public static readonly Regex Instance = new(@"""installdir""\s*""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AppIdRegex_12
{
    public static readonly Regex Instance = new(@"""appid""\s*""(\d+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__NameRegex_13
{
    public static readonly Regex Instance = new(@"""name""\s*""([^""]+)""", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SteamDbRegex_14
{
    public static readonly Regex Instance = new(@"steamdb\.info/app/(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__StoreRegex_15
{
    public static readonly Regex Instance = new(@"store\.steampowered\.com/(?:agecheck/)?app/(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__CommunityRegex_16
{
    public static readonly Regex Instance = new(@"steamcommunity\.com/app/(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SteamProtocolRegex_17
{
    public static readonly Regex Instance = new(@"steam://(?:store|install|run|rungameid)/(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}

internal sealed class _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SharedFromAppRegex_18
{
    public static readonly Regex Instance = new(@"Shared\s+from\s+App\s+(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}
