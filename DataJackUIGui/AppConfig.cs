using System.Linq;

namespace DataJackUIGui;

public static class AppConfig
{
	public const string AuthWorkerUrl = "https://auth.netrunnergames.workers.dev";

	public const string AuthAnonKey = "";

	public const string ApiBaseUrl = "https://auth.netrunnergames.workers.dev";

	public const string BotAccountEmailDomain = "@auth.netrunnergames.workers.dev";

	public const string HubcapBaseUrl = "https://hubcapmanifest.com";

	public const int OAuthCallbackPort = 53789;

	public const string OAuthCallbackUrl = "http://localhost:53789/callback";

	public const string DiscordClientId = "1553794813411721216";

	public const string DiscordAuthWorkerUrl = "https://auth.netrunnergames.workers.dev/api/login";

	public const string DiscordOAuthScopes = "identify guilds";

	public const string RequiredDiscordServerId = "";

	public const string OwnerDiscordId = "1017703425263280198";

	public static readonly string[] OwnerDiscordIds = new string[1] { "1017703425263280198" };

	public const int DailyDownloadLimit = 25;

	public const string SteamStoreSearchUrl = "https://store.steampowered.com/api/storesearch/";

	public const string SteamFeaturedUrl = "https://store.steampowered.com/api/featuredcategories";

	public const string HardwareAppIdListUrl = "https://raw.githubusercontent.com/jsnli/steamappidlist/master/data/hardware_appid.json";

	public const string SteamlessRepo = "atom0s/Steamless";

	public const string SteamAutoCrackRepo = "SteamAutoCracks/Steam-auto-crack";

	public const string DepotDownloaderRepo = "SteamAutoCracks/DepotDownloaderMod";

	public const string ManifestBackendUrl = "https://generator.ryuu.lol";

	public const string ManifestBackendUserAgent = "DataJackUI/2.0";

	public const string DefaultUserAgent = "DataJackUI/2.0";

	public const string DonateKeysEndpoint = "https://bots.netrunnergames.workers.dev/api/keys/donate";

	public const string DonateKeysLookupEndpoint = "https://bots.netrunnergames.workers.dev/api/keys";

	public const string DonateKeysUserAgent = "DataJackUI/2.0";

	public const string AnalyticsEndpoint = "https://analytics.netrunnergames.workers.dev/api/launch";

	public static readonly string[] GithubReleasesRepos = new string[1] { "https://github.com/NetrunnerGamesTeam/DataJackUI" };

	public const string PluginReleasesOwner = "NetrunnerGamesTeam";

	public const string PluginReleasesRepo = "Jack-in";

	public static readonly string[] GithubApiMirrors = new string[1] { "https://proxy.netrunnergames.workers.dev/gh/" };

	public static readonly string[] GithubDownloadMirrors = new string[4] { "https://proxy.netrunnergames.workers.dev/gh/", "https://ghproxy.net/", "https://ghfast.top/", "https://gh.ddlc.top/" };

	public static string GithubReleasesRepo => GithubReleasesRepos[0];

	public static bool IsOwnerDiscordId(string? id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return OwnerDiscordIds.Contains<string>(id);
		}
		return false;
	}
}
