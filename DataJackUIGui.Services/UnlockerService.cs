using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services;

public class UnlockerService(SteamService steam, SettingsService settings, CacheService cache, GithubProxy gh)
{
	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5.0);

	private readonly Dictionary<UnlockerMode, (GithubRelease release, DateTime fetchedAt)> _releaseCache = new Dictionary<UnlockerMode, (GithubRelease, DateTime)>();

	private readonly Dictionary<UnlockerMode, (UpdateManifest manifest, DateTime fetchedAt)> _manifestCache = new Dictionary<UnlockerMode, (UpdateManifest, DateTime)>();

	private const string BstManifestUrl = "https://raw.githubusercontent.com/NetrunnerGames/DataJackUI/refs/heads/main/updates/opensteamtool/latest.toml";

	private const string MirrorRepoOwner = "mendy-tools";

	private const string MirrorRepo = "verynotsusdllsthataredefnotstrelated";

	private const string OstLuaPath = "config/stplug-in";

	public IReadOnlyList<ModeDefinition> Modes { get; } = new ModeDefinition[2]
	{
		new ModeDefinition(UnlockerMode.IceBreaker, "IceBreaker", Strings.Mode_Desc_IceBreaker, ModeKind.Zip, "NetrunnerGamesTeam", "IceBreaker", null, new string[1] { "version.dll" }, null),
		new ModeDefinition(UnlockerMode.Ost, "OpenSteamTools", Strings.Mode_Desc_Ost, ModeKind.Zip, "OpenSteam001", "OpenSteamTool", null, new string[3] { "dwmapi.dll", "xinput1_4.dll", "OpenSteamTool.dll" }, "OpenSteamTool-{version}-Release.zip")
	};

	public UnlockerMode? SelectedMode
	{
		get
		{
			UnlockerMode m;
			return Enum.TryParse<UnlockerMode>(settings.SelectedMode, out m) ? m : UnlockerMode.IceBreaker;
		}
	}

	public string? SelectedModeDisplayName
	{
		get
		{
			UnlockerMode? selectedMode = SelectedMode;
			if (selectedMode.HasValue)
			{
				UnlockerMode m = selectedMode.GetValueOrDefault();
				return Def(m).DisplayName;
			}
			return null;
		}
	}

	private ModeDefinition Def(UnlockerMode mode)
	{
		return Modes.First((ModeDefinition m) => m.Mode == mode);
	}

	public void EnsureLuaPathRegistered()
	{
		UnlockerMode? selectedMode = SelectedMode;
		bool flag;
		if (selectedMode.HasValue)
		{
			UnlockerMode valueOrDefault = selectedMode.GetValueOrDefault();
			if ((uint)valueOrDefault <= 1u)
			{
				flag = true;
				goto IL_0022;
			}
		}
		flag = false;
		goto IL_0022;
		IL_0022:
		if (!flag)
		{
			return;
		}
		string? root = steam.EffectivePath;
		if (root == null)
		{
			return;
		}
		try
		{
			EnsureOpenSteamToolLuaPath(root);
		}
		catch
		{
		}
	}

	public ModeState GetLocalState(UnlockerMode mode)
	{
		bool active = SelectedMode == mode;
		string? root = steam.EffectivePath;
		if (root == null || !steam.IsValid)
		{
			return new ModeState(mode, ModeStatus.Unknown, active, null);
		}
		switch (mode)
		{
		case UnlockerMode.IceBreaker:
		{
			bool installed2 = File.Exists(Path.Combine(root, "version.dll"));
			return new ModeState(mode, (!installed2) ? ModeStatus.NotInstalled : ModeStatus.UpToDate, active, null);
		}
		case UnlockerMode.Ost:
		{
			bool installed = File.Exists(Path.Combine(root, "OpenSteamTool.dll")) || File.Exists(Path.Combine(root, "dwmapi.dll"));
			return new ModeState(mode, (!installed) ? ModeStatus.NotInstalled : ModeStatus.UpToDate, active, null);
		}
		default:
			return new ModeState(mode, ModeStatus.Unknown, active, null);
		}
	}

	public async Task<ModeState> GetStateAsync(UnlockerMode mode, bool forceRefresh = false, CancellationToken ct = default(CancellationToken))
	{
		ModeDefinition def = Def(mode);
		bool active = SelectedMode == mode;
		string? root = steam.EffectivePath;
		if (root == null || !steam.IsValid)
		{
			return new ModeState(mode, ModeStatus.Unknown, active, null);
		}
		switch (mode)
		{
		case UnlockerMode.IceBreaker:
		{
			string local = Path.Combine(root, "version.dll");
			bool installed = File.Exists(local);
			GithubRelease? release = await FetchReleaseAsync(def, forceRefresh, ct);
			string latestTag2 = release?.TagName ?? "v1.0a";
			ModeStatus status = ((!installed) ? ModeStatus.NotInstalled : ModeStatus.UpToDate);
			if (installed && release != null)
			{
				string? wanted = AssetDigest(release, "version.dll");
				if (wanted != null && !AssetHash.OfFile(local).Equals(wanted, StringComparison.OrdinalIgnoreCase))
				{
					status = ModeStatus.UpdateAvailable;
				}
			}
			return new ModeState(mode, status, active, latestTag2);
		}
		case UnlockerMode.Ost:
			var (ostStatus, latestTag) = await OstStatusAsync(def, root, forceRefresh, ct);
			return new ModeState(mode, ostStatus, active, latestTag);
		default:
			return new ModeState(mode, ModeStatus.Unknown, active, null);
		}
	}

	private static ModeStatus ManifestStatus(UpdateManifest manifest, string root)
	{
		string local = Path.Combine(root, manifest.File);
		if (!File.Exists(local))
		{
			return ModeStatus.NotInstalled;
		}
		if (!AssetHash.OfFile(local).Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase))
		{
			return ModeStatus.UpdateAvailable;
		}
		return ModeStatus.UpToDate;
	}

	private async Task<(ModeStatus status, string? latestTag)> OstStatusAsync(ModeDefinition def, string root, bool forceRefresh, CancellationToken ct)
	{
		GithubRelease? release = await FetchReleaseAsync(def, forceRefresh, ct);
		string path = Path.Combine(root, "OpenSteamTool.dll");
		string dwmapi = Path.Combine(root, "dwmapi.dll");
		if (!File.Exists(path) && !File.Exists(dwmapi))
		{
			return (status: ModeStatus.NotInstalled, latestTag: release?.TagName);
		}
		if (release == null)
		{
			return (status: ModeStatus.Unknown, latestTag: cache.OpenSteamToolsInstalledVersion);
		}
		if (!string.IsNullOrEmpty(cache.OpenSteamToolsInstalledVersion))
		{
			if (string.Equals(cache.OpenSteamToolsInstalledVersion, release.TagName, StringComparison.OrdinalIgnoreCase))
			{
				return (status: ModeStatus.UpToDate, latestTag: release.TagName);
			}
			return (status: ModeStatus.UpdateAvailable, latestTag: release.TagName);
		}
		GithubAsset? zipAsset = FindZipAsset(def, release);
		if (zipAsset != null)
		{
			string? cachedDigest = cache.OpenSteamToolsInstalledZipDigest;
			if (cachedDigest != null)
			{
				cachedDigest.Equals(AssetHash.ParseDigest(zipAsset.Digest), StringComparison.OrdinalIgnoreCase);
				cache.OpenSteamToolsInstalledVersion = release.TagName;
				return (status: ModeStatus.UpToDate, latestTag: release.TagName);
			}
		}
		cache.OpenSteamToolsInstalledVersion = release.TagName;
		return (status: ModeStatus.UpToDate, latestTag: release.TagName);
	}

	private async Task<(ModeStatus status, string? latestTag)> OstMirrorStatusAsync(string root, CancellationToken ct)
	{
		string dwmapi = Path.Combine(root, "dwmapi.dll");
		if (!File.Exists(dwmapi))
		{
			return (status: ModeStatus.NotInstalled, latestTag: null);
		}
		List<GithubRelease>? releases = await FetchAllReleasesAsync("mendy-tools", "verynotsusdllsthataredefnotstrelated", null, ct);
		if (releases == null)
		{
			return (status: ModeStatus.Unknown, latestTag: null);
		}
		List<GithubRelease> ost = (from r in releases
			where r.TagName.StartsWith("ost-", StringComparison.OrdinalIgnoreCase)
			orderby r.PublishedAt ?? DateTimeOffset.MinValue descending
			select r).ToList();
		if (ost.Count == 0)
		{
			return (status: ModeStatus.Unknown, latestTag: null);
		}
		GithubRelease latest = ost[0];
		string dwmHash = AssetHash.OfFile(dwmapi);
		if (AssetDigest(latest, "dwmapi.dll") == dwmHash)
		{
			return (status: ModeStatus.UpToDate, latestTag: latest.TagName);
		}
		return (status: ModeStatus.UpdateAvailable, latestTag: latest.TagName);
	}

	public async Task<ModeInstallResult> InstallAsync(UnlockerMode mode, IProgress<double?>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		ModeDefinition def = Def(mode);
		if (def.Kind == ModeKind.Manual)
		{
			settings.SelectedMode = mode.ToString();
			return ModeInstallResult.Ok();
		}
		string? root = steam.EffectivePath;
		if (root == null || !steam.IsValid)
		{
			return ModeInstallResult.Fail(Strings.Err_SteamNotFound);
		}
		if (mode == UnlockerMode.IceBreaker)
		{
			return await InstallIceBreakerFromReleaseAsync(root, def, progress, ct);
		}
		var (version, zipUrl, zipName, wantedZipDigest, manifest) = await ResolveReleaseAsync(def, ct);
		if (version == null)
		{
			return ModeInstallResult.Fail(zipUrl);
		}
		string staging = Path.Combine(Path.GetTempPath(), "DataJackUIGui", "mode", Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(staging);
			var (staged, zipDigest, err) = await StageAndVerifyFilesAsync(def, staging, zipUrl, zipName, wantedZipDigest, manifest, progress, ct);
			if (err != null)
			{
				return ModeInstallResult.Fail(err);
			}
			List<string> failed = CopyToSteamRoot(root!, def!, staged!);
			settings.SelectedMode = mode.ToString();
			cache.OpenSteamToolsInstalledZipDigest = zipDigest;
			cache.OpenSteamToolsInstalledVersion = version;
			try
			{
				EnsureOpenSteamToolLuaPath(root);
			}
			catch
			{
			}
			return (failed.Count > 0) ? new ModeInstallResult(Success: false, string.Format(Strings.Err_WriteFailedCount, failed.Count), failed) : ModeInstallResult.Ok();
		}
		catch (OperationCanceledException)
		{
			return ModeInstallResult.Fail(Strings.Err_Cancelled);
		}
		catch (Exception ex2)
		{
			return ModeInstallResult.Fail(ex2.Message);
		}
		finally
		{
			try
			{
				Directory.Delete(staging, recursive: true);
			}
			catch
			{
			}
		}
	}

	private async Task<ModeInstallResult> InstallIceBreakerFromReleaseAsync(string root, ModeDefinition def, IProgress<double?>? progress, CancellationToken ct)
	{
		string dwmapi = Path.Combine(root, "dwmapi.dll");
		if (File.Exists(dwmapi))
		{
			try
			{
				File.Delete(dwmapi);
			}
			catch
			{
			}
		}
		string xinput = Path.Combine(root, "xinput1_4.dll");
		if (File.Exists(xinput))
		{
			try
			{
				File.Delete(xinput);
			}
			catch
			{
			}
		}
		GithubRelease? release = await FetchReleaseAsync(def, forceRefresh: true, ct);
		string staging = Path.Combine(Path.GetTempPath(), "DataJackUIGui", "icebreaker", Guid.NewGuid().ToString("N"));
		try
		{
			Directory.CreateDirectory(staging);
			string dest = Path.Combine(root, "version.dll");
			if (release != null)
			{
				GithubAsset? dllAsset = FindAsset(release, "version.dll");
				GithubAsset? zipAsset = FindZipAsset(def, release);
				if (dllAsset != null)
				{
					string tmp = Path.Combine(staging, "version.dll");
					await DownloadToFileAsync(dllAsset.DownloadUrl, tmp, progress, ct);
					File.Copy(tmp, dest, overwrite: true);
				}
				else if (zipAsset != null)
				{
					string tmp = Path.Combine(staging, zipAsset.Name);
					await DownloadToFileAsync(zipAsset.DownloadUrl, tmp, progress, ct);
					if (!ExtractWanted(tmp, def.PlaceFiles, staging).TryGetValue("version.dll", out string? stagedDll))
					{
						return ModeInstallResult.Fail(string.Format(Strings.Err_DownloadMissingFiles, "version.dll"));
					}
					File.Copy(stagedDll, dest, overwrite: true);
				}
				else
				{
					string localFallback = Path.Combine(AppContext.BaseDirectory, "Resources", "version.dll");
					if (!File.Exists(localFallback))
					{
						return ModeInstallResult.Fail(string.Format(Strings.Err_ReleaseMissingFile, "version.dll"));
					}
					File.Copy(localFallback, dest, overwrite: true);
				}
			}
			else
			{
				string localFallback2 = Path.Combine(AppContext.BaseDirectory, "Resources", "version.dll");
				if (!File.Exists(localFallback2))
				{
					return ModeInstallResult.Fail(Strings.Err_GithubUnreachable);
				}
				File.Copy(localFallback2, dest, overwrite: true);
			}
			StampNow(dest);
			settings.SelectedMode = UnlockerMode.IceBreaker.ToString();
			try
			{
				EnsureOpenSteamToolLuaPath(root);
			}
			catch
			{
			}
			return ModeInstallResult.Ok();
		}
		catch (OperationCanceledException)
		{
			return ModeInstallResult.Fail(Strings.Err_Cancelled);
		}
		catch (Exception ex2)
		{
			return ModeInstallResult.Fail(ex2.Message);
		}
		finally
		{
			try
			{
				Directory.Delete(staging, recursive: true);
			}
			catch
			{
			}
		}
	}

	private async Task<(string? version, string urlOrError, string zipName, string? wantedZipDigest, UpdateManifest? manifest)> ResolveReleaseAsync(ModeDefinition def, CancellationToken ct)
	{
		if (def.UpdateManifestUrl != null)
		{
			UpdateManifest? manifest = await FetchUpdateManifestAsync(def, forceRefresh: false, ct);
			if (manifest is null)
			{
				return (version: null, urlOrError: Strings.Err_UpdateServerUnreachable, zipName: "", wantedZipDigest: null, manifest: null);
			}
			string zipName = (def.ZipAssetPattern ?? "").Replace("{version}", manifest.Version);
			string zipUrl = $"https://github.com/{def.Owner}/{def.Repo}/releases/download/{manifest.Version}/{zipName}";
			return (version: manifest.Version, urlOrError: zipUrl, zipName: zipName, wantedZipDigest: null, manifest: manifest);
		}
		GithubRelease? release = await FetchReleaseAsync(def, forceRefresh: false, ct);
		if (release == null)
		{
			return (version: null, urlOrError: Strings.Err_GithubUnreachable, zipName: "", wantedZipDigest: null, manifest: null);
		}
		GithubAsset? asset = FindZipAsset(def, release);
		if (asset == null)
		{
			return (version: null, urlOrError: Strings.Err_ReleaseMissingDownload, zipName: "", wantedZipDigest: null, manifest: null);
		}
		return (version: release.TagName, urlOrError: asset.DownloadUrl, zipName: asset.Name, wantedZipDigest: AssetHash.ParseDigest(asset.Digest), manifest: null);
	}

	private async Task<(Dictionary<string, string>? staged, string? zipDigest, string? err)> StageAndVerifyFilesAsync(ModeDefinition def, string staging, string zipUrl, string zipName, string? wantedZipDigest, UpdateManifest? manifest, IProgress<double?>? progress, CancellationToken ct)
	{
		string zipPath = Path.Combine(staging, zipName);
		await DownloadToFileAsync(zipUrl, zipPath, progress, ct);
		string zipDigest = AssetHash.OfFile(zipPath);
		if (wantedZipDigest != null)
		{
			if (!zipDigest.Equals(wantedZipDigest, StringComparison.OrdinalIgnoreCase))
			{
				return (staged: null, zipDigest: null, err: Strings.Err_VerifyFailed);
			}
		}
		Dictionary<string, string> staged = ExtractWanted(zipPath, def.PlaceFiles, staging);
		List<string> missing = def.PlaceFiles.Where((string f) => !staged.ContainsKey(f)).ToList();
		if (missing.Count > 0)
		{
			return (staged: null, zipDigest: null, err: string.Format(Strings.Err_DownloadMissingFiles, string.Join(", ", missing)));
		}
		if (manifest is not null && staged.TryGetValue(manifest.File, out string? payload) && !AssetHash.OfFile(payload).Equals(manifest.Sha256, StringComparison.OrdinalIgnoreCase))
		{
			return (staged: null, zipDigest: null, err: string.Format(Strings.Err_VerifyFailedFile, manifest.File));
		}
		return (staged: staged, zipDigest: zipDigest, err: null);
	}

	private List<string> CopyToSteamRoot(string root, ModeDefinition def, Dictionary<string, string> staged)
	{
		List<string> failed = new List<string>();
		string[] placeFiles = def.PlaceFiles;
		foreach (string file in placeFiles)
		{
			try
			{
				string dest = Path.Combine(root, file);
				File.Copy(staged[file], dest, overwrite: true);
				StampNow(dest);
			}
			catch
			{
				failed.Add(file);
			}
		}
		return failed;
	}

	public async Task<UnlockerMode?> DetectActiveModeAsync(CancellationToken ct = default(CancellationToken))
	{
		string? root = steam.EffectivePath;
		if (root == null || !steam.IsValid)
		{
			return null;
		}
		if (File.Exists(Path.Combine(root, "version.dll")))
		{
			settings.SelectedMode = UnlockerMode.IceBreaker.ToString();
			return UnlockerMode.IceBreaker;
		}
		if (File.Exists(Path.Combine(root, "OpenSteamTool.dll")))
		{
			settings.SelectedMode = UnlockerMode.Ost.ToString();
			return UnlockerMode.Ost;
		}
		if (File.Exists(Path.Combine(root, "dwmapi.dll")) || File.Exists(Path.Combine(root, "xinput1_4.dll")))
		{
			settings.SelectedMode = UnlockerMode.Ost.ToString();
			return UnlockerMode.Ost;
		}
		UnlockerMode? detected = await DetectStableOst(root, ct);
		if (detected.HasValue)
		{
			UnlockerMode m = detected.GetValueOrDefault();
			settings.SelectedMode = m.ToString();
		}
		return detected;
	}

	private async Task<UnlockerMode?> DetectStableOst(string root, CancellationToken ct)
	{
		string dwmapi = Path.Combine(root, "dwmapi.dll");
		string xinput = Path.Combine(root, "xinput1_4.dll");
		if (!File.Exists(dwmapi) || !File.Exists(xinput))
		{
			return null;
		}
		List<GithubRelease>? tagged = (await FetchAllReleasesAsync("mendy-tools", "verynotsusdllsthataredefnotstrelated", null, ct))?.Where((GithubRelease r) => r.TagName.StartsWith("ost-", StringComparison.OrdinalIgnoreCase)).ToList();
		if (tagged != null && tagged.Count > 0)
		{
			string dwmHash = AssetHash.OfFile(dwmapi);
			string xinHash = AssetHash.OfFile(xinput);
			if (tagged.Any((GithubRelease r) => AssetDigest(r, "dwmapi.dll") == dwmHash) && tagged.Any((GithubRelease r) => AssetDigest(r, "xinput1_4.dll") == xinHash))
			{
				return UnlockerMode.Ost;
			}
		}
		return null;
	}

	private static string? AssetDigest(GithubRelease r, string assetName)
	{
		return AssetHash.ParseDigest(r.Assets.FirstOrDefault((GithubAsset a) => a.Name.Equals(assetName, StringComparison.OrdinalIgnoreCase))?.Digest);
	}

	private static GithubAsset? FindAsset(GithubRelease r, string assetName)
	{
		return r.Assets.FirstOrDefault((GithubAsset a) => a.Name.Equals(assetName, StringComparison.OrdinalIgnoreCase));
	}

	private async Task<List<GithubRelease>?> FetchAllReleasesAsync(string owner, string repo, string? tag, CancellationToken ct)
	{
		string url = ((tag != null) ? $"https://api.github.com/repos/{owner}/{repo}/releases/tags/{tag}" : $"https://api.github.com/repos/{owner}/{repo}/releases?per_page=100");
		try
		{
			using HttpResponseMessage? res = await gh.SendAsync(url, ct);
			if (res == null || !res.IsSuccessStatusCode)
			{
				return null;
			}
			string body = await res.Content.ReadAsStringAsync(ct);
			if (tag != null)
			{
				GithubRelease? one = JsonSerializer.Deserialize<GithubRelease>(body, JsonOpts);
				return (one == null) ? null : new List<GithubRelease>(1) { one };
			}
			return JsonSerializer.Deserialize<List<GithubRelease>>(body, JsonOpts);
		}
		catch
		{
			return null;
		}
	}

	private static void EnsureOpenSteamToolLuaPath(string steamRoot)
	{
		EnsureDataJackJsonLuaPath(steamRoot);
		string tomlPath = Path.Combine(steamRoot, "opensteamtool.toml");
		if (!File.Exists(tomlPath))
		{
			File.WriteAllText(tomlPath, "[lua]\npaths = [\"config/stplug-in\"]\n");
			return;
		}
		List<string> lines = File.ReadAllLines(tomlPath).ToList();
		int luaHeader = lines.FindIndex((string l) => IsActiveTableHeader(l, "lua"));
		if (luaHeader < 0)
		{
			if (lines.Count > 0)
			{
				if (lines[lines.Count - 1].Trim().Length > 0)
				{
					lines.Add("");
				}
			}
			lines.Add("[lua]");
			lines.Add("paths = [\"config/stplug-in\"]");
			File.WriteAllLines(tomlPath, lines);
			return;
		}
		int sectionEnd = lines.FindIndex(luaHeader + 1, IsActiveAnyTableHeader);
		if (sectionEnd < 0)
		{
			sectionEnd = lines.Count;
		}
		int pathsStart = FindPathsArray(lines, luaHeader, sectionEnd);
		if (pathsStart < 0)
		{
			lines.Insert(luaHeader + 1, "paths = [\"config/stplug-in\"]");
			File.WriteAllLines(tomlPath, lines);
			return;
		}
		int pathsEnd;
		for (pathsEnd = pathsStart; pathsEnd < sectionEnd && !lines[pathsEnd].Contains(']'); pathsEnd++)
		{
		}
		if (pathsEnd >= sectionEnd)
		{
			pathsEnd = sectionEnd - 1;
		}
		if (!Regex.IsMatch(string.Join("\n", lines.GetRange(pathsStart, pathsEnd - pathsStart + 1)), "[\"']\\s*" + Regex.Escape("config/stplug-in").Replace("/", "[/\\\\]+") + "\\s*[\"']", RegexOptions.IgnoreCase))
		{
			int closeLine = pathsEnd;
			string line = lines[closeLine];
			int bracket = line.LastIndexOf(']');
			string before = line.Substring(0, bracket).TrimEnd();
			string newBefore = (Regex.IsMatch(before, "\\[\\s*$") ? (before + " \"config/stplug-in\"") : (before + ", \"config/stplug-in\""));
			string text = line;
			int num = bracket;
			lines[closeLine] = newBefore + text.Substring(num, text.Length - num);
			File.WriteAllLines(tomlPath, lines);
		}
	}

	private static int FindPathsArray(List<string> lines, int luaHeader, int sectionEnd)
	{
		for (int i = luaHeader + 1; i < sectionEnd; i++)
		{
			string t = lines[i].TrimStart();
			if (!t.StartsWith('#') && Regex.IsMatch(t, "^paths\\s*="))
			{
				return i;
			}
		}
		return -1;
	}

	private static bool IsActiveTableHeader(string line, string name)
	{
		string t = line.TrimStart();
		if (!t.StartsWith('#'))
		{
			return Regex.IsMatch(t, "^\\[\\s*" + Regex.Escape(name) + "\\s*\\]");
		}
		return false;
	}

	private static bool IsActiveAnyTableHeader(string line)
	{
		string t = line.TrimStart();
		if (!t.StartsWith('#'))
		{
			return Regex.IsMatch(t, "^\\[[^\\[].*\\]");
		}
		return false;
	}

	private static void EnsureDataJackJsonLuaPath(string steamRoot)
	{
		try
		{
			string jsonPath = Path.Combine(steamRoot, "datajack.json");
			Dictionary<string, object> dict = new Dictionary<string, object>();
			if (File.Exists(jsonPath))
			{
				try
				{
					Dictionary<string, object>? existing = JsonSerializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(jsonPath));
					if (existing != null)
					{
						dict = existing;
					}
				}
				catch
				{
				}
			}
			Dictionary<string, object> luaSection = new Dictionary<string, object>();
			List<string> paths = new List<string>(new List<string> { "config/stplug-in", "config/lua", "config/datalua" });
			if (dict.TryGetValue("lua", out var rawLua) && rawLua is JsonElement { ValueKind: JsonValueKind.Object } el)
			{
				EnsureJsonHasLuaPath(el, luaSection, paths);
			}
			luaSection["enabled"] = true;
			luaSection["paths"] = paths;
			dict["lua"] = luaSection;
			string json = JsonSerializer.Serialize(dict, new JsonSerializerOptions
			{
				WriteIndented = true
			});
			File.WriteAllText(jsonPath, json);
		}
		catch
		{
		}
	}

	private static void EnsureJsonHasLuaPath(JsonElement el, Dictionary<string, object> luaSection, List<string> paths)
	{
		foreach (JsonProperty prop in el.EnumerateObject())
		{
			if (prop.NameEquals("paths") && prop.Value.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item2 in prop.Value.EnumerateArray())
				{
					string s = item2.GetString() ?? "";
					if (!string.IsNullOrEmpty(s) && !paths.Contains(s))
					{
						paths.Add(s);
					}
				}
			}
			else
			{
				luaSection[prop.Name] = ((prop.Value.ValueKind == JsonValueKind.True) ? ((object)true) : ((prop.Value.ValueKind == JsonValueKind.False) ? ((object)false) : prop.Value.ToString()));
			}
		}
	}

	private async Task<GithubRelease?> FetchReleaseAsync(ModeDefinition def, bool forceRefresh, CancellationToken ct)
	{
		if (!forceRefresh && _releaseCache.TryGetValue(def.Mode, out (GithubRelease, DateTime) cached) && DateTime.UtcNow - cached.Item2 < CacheTtl)
		{
			return cached.Item1;
		}
		string url = ((def.FixedTag != null) ? $"https://api.github.com/repos/{def.Owner}/{def.Repo}/releases/tags/{def.FixedTag}" : $"https://api.github.com/repos/{def.Owner}/{def.Repo}/releases/latest");
		try
		{
			using HttpResponseMessage? res = await gh.SendAsync(url, ct);
			if (res == null || !res.IsSuccessStatusCode)
			{
				return null;
			}
			GithubRelease? release = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
			if (release != null)
			{
				_releaseCache[def.Mode] = (release, DateTime.UtcNow);
			}
			return release;
		}
		catch
		{
			return null;
		}
	}

	private async Task<UpdateManifest?> FetchUpdateManifestAsync(ModeDefinition def, bool forceRefresh, CancellationToken ct)
	{
		if (def.UpdateManifestUrl == null)
		{
			return null;
		}
		if (!forceRefresh && _manifestCache.TryGetValue(def.Mode, out (UpdateManifest, DateTime) cached) && DateTime.UtcNow - cached.Item2 < CacheTtl)
		{
			return cached.Item1;
		}
		try
		{
			using HttpResponseMessage? res = await gh.SendAsync(def.UpdateManifestUrl, ct);
			if (res == null || !res.IsSuccessStatusCode)
			{
				return null;
			}
			UpdateManifest? manifest = ParseUpdateManifest(await res.Content.ReadAsStringAsync(ct));
			if (manifest is not null)
			{
				_manifestCache[def.Mode] = (manifest, DateTime.UtcNow);
			}
			return manifest;
		}
		catch
		{
			return null;
		}
	}

	private static UpdateManifest? ParseUpdateManifest(string toml)
	{
		string? version = null;
		string? path = null;
		string? sha = null;
		string[] array = toml.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string line = array[i].Trim();
			if (line.Length == 0 || line[0] == '#')
			{
				continue;
			}
			int eq = line.IndexOf('=');
			if (eq >= 0)
			{
				string key = line.Substring(0, eq).Trim();
				string text = line;
				int num = eq + 1;
				string value = text.Substring(num, text.Length - num).Trim().Trim('"');
				switch (key)
				{
				case "version":
					version = value;
					break;
				case "path":
					path = value;
					break;
				case "sha256":
					sha = value;
					break;
				}
			}
		}
		bool flag = ((version == null || version == "") ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((path == null || path == "") ? true : false);
			flag2 = flag3;
		}
		bool flag4 = flag2;
		if (!flag4)
		{
			bool flag3 = ((sha == null || sha == "") ? true : false);
			flag4 = flag3;
		}
		if (flag4)
		{
			return null;
		}
		return new UpdateManifest(version!, Path.GetFileName(path)!, sha!.ToLowerInvariant());
	}

	private static GithubAsset? FindZipAsset(ModeDefinition def, GithubRelease release)
	{
		string wanted = (def.ZipAssetPattern ?? "").Replace("{version}", release.TagName);
		return release.Assets.FirstOrDefault((GithubAsset a) => a.Name.Equals(wanted, StringComparison.OrdinalIgnoreCase) && !a.Name.Contains("Debug", StringComparison.OrdinalIgnoreCase)) ?? release.Assets.FirstOrDefault((GithubAsset a) => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && a.Name.Contains("Release", StringComparison.OrdinalIgnoreCase) && !a.Name.Contains("Debug", StringComparison.OrdinalIgnoreCase));
	}

	private static Dictionary<string, string> ExtractWanted(string zipPath, string[] wanted, string destDir)
	{
		Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		using ZipArchive archive = ZipFile.OpenRead(zipPath);
		foreach (ZipArchiveEntry entry in archive.Entries)
		{
			if (!string.IsNullOrEmpty(entry.Name))
			{
				string? match = wanted.FirstOrDefault((string w) => w.Equals(entry.Name, StringComparison.OrdinalIgnoreCase));
				if (match != null && !result.ContainsKey(match))
				{
					string dest = Path.Combine(destDir, match);
					entry.ExtractToFile(dest, overwrite: true);
					result[match] = dest;
				}
			}
		}
		return result;
	}

	private Task DownloadToFileAsync(string url, string destPath, IProgress<double?>? progress, CancellationToken ct)
	{
		return gh.DownloadAsync(url, destPath, progress, ct);
	}

	private static void StampNow(string path)
	{
		try
		{
			DateTime now = DateTime.Now;
			File.SetCreationTime(path, now);
			File.SetLastWriteTime(path, now);
		}
		catch
		{
		}
	}
}
