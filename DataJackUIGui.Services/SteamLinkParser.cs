using System.CodeDom.Compiler;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;

namespace DataJackUIGui.Services;

public static class SteamLinkParser
{
	private const long MaxAppId = 2000000000L;
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex SteamDbRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SteamDbRegex_14.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex StoreRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__StoreRegex_15.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex CommunityRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__CommunityRegex_16.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex SteamProtocolRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SteamProtocolRegex_17.Instance;
	}

	public static long? AppIdFrom(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		Regex[] array = new Regex[4]
		{
			SteamDbRegex(),
			StoreRegex(),
			CommunityRegex(),
			SteamProtocolRegex()
		};
		for (int i = 0; i < array.Length; i++)
		{
			Match match = array[i].Match(text);
			if (match.Success && long.TryParse(match.Groups[1].Value, out var appId) && appId > 0 && appId < 2000000000)
			{
				return appId;
			}
		}
		return null;
	}
}
