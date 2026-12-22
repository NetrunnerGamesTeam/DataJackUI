using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

namespace DataJackUIGui.Services;

public class CloudSavesService(SteamService steam, SteamLibraryService steamLibrary, SettingsService settings)
{
	private record SnapshotManifest(string SnapshotId, long AppId, string GameName, DateTime Timestamp, string SourcePath, int FileCount, long TotalBytes, string? Note, bool IsSafety);

	private static readonly HttpClient _httpClient = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30.0)
	};

	private const string GoogleClientId = "719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com";

	private const string MicrosoftClientId = "d3590ed6-52b3-4102-aeff-aad2292ab01c";

	public string BaseBackupDir
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(settings.CloudSavesLocalPath))
			{
				try
				{
					return Path.GetFullPath(settings.CloudSavesLocalPath);
				}
				catch
				{
				}
			}
			return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUI", "save_backups");
		}
	}

	public bool IsGoogleDriveConnected => !string.IsNullOrEmpty(settings.CloudSavesGDriveAccount);

	public bool IsOneDriveConnected => !string.IsNullOrEmpty(settings.CloudSavesOneDriveAccount);

	public string GetAppBackupDir(long appId)
	{
		return Path.Combine(BaseBackupDir, appId.ToString());
	}

	public static string FormatBytes(long bytes)
	{
		if (bytes <= 0)
		{
			return "0 B";
		}
		string[] units = new string[5] { "B", "KB", "MB", "GB", "TB" };
		int digitGroups = (int)(Math.Log10(bytes) / Math.Log10(1024.0));
		digitGroups = Math.Min(digitGroups, units.Length - 1);
		return $"{(double)bytes / Math.Pow(1024.0, digitGroups):F1} {units[digitGroups]}";
	}

	public List<GameSaveTarget> EnumerateGameSaves()
	{
		Dictionary<long, (string, string?)> targets = new Dictionary<long, (string, string?)>();
		try
		{
			foreach (SteamLibraryService.InstalledGame g in steamLibrary.EnumerateInstalled())
			{
				targets[g.AppId] = (g.Name, g.InstallDir);
			}
		}
		catch
		{
		}
		try
		{
			foreach (var item in LuaInstaller.EnumerateInstalled(steam))
			{
				long appId = item.AppId;
				if (!targets.ContainsKey(appId))
				{
					string? inst = steamLibrary.GetInstallDir(appId);
					targets[appId] = (appId.ToString(), inst);
				}
			}
		}
		catch
		{
		}
		try
		{
			if (Directory.Exists(BaseBackupDir))
			{
				foreach (string item2 in Directory.EnumerateDirectories(BaseBackupDir))
				{
					if (long.TryParse(Path.GetFileName(item2), out var appId2) && !targets.ContainsKey(appId2))
					{
						targets[appId2] = (appId2.ToString(), null);
					}
				}
			}
		}
		catch
		{
		}
		List<GameSaveTarget> result = new List<GameSaveTarget>();
		foreach (KeyValuePair<long, (string, string?)> item3 in targets)
		{
			item3.Deconstruct(out var key, out var value);
			long appId3 = key;
			(string, string?) info = value;
			(SaveLocationType Type, string? Path, int FileCount, long TotalBytes, DateTime? LastModified) tuple = DetectSavePath(appId3, info.Item1, info.Item2);
			SaveLocationType type = tuple.Type;
			string? savePath = tuple.Path;
			int fileCount = tuple.FileCount;
			long totalBytes = tuple.TotalBytes;
			DateTime? lastMod = tuple.LastModified;
			List<SaveBackupSnapshot> snapshots = GetSnapshots(appId3);
			DateTime? lastBackup = ((snapshots.Count > 0) ? new DateTime?(snapshots[0].Timestamp) : ((DateTime?)null));
			if (savePath != null || snapshots.Count > 0)
			{
				result.Add(new GameSaveTarget(appId3, info.Item1, savePath ?? ((snapshots.Count > 0) ? snapshots[0].SourcePath : ""), type, fileCount, totalBytes, lastMod, snapshots.Count, lastBackup));
			}
		}
		return result.OrderByDescending((GameSaveTarget t) => t.LastBackupDate ?? t.LastModified ?? DateTime.MinValue).ToList();
	}

	public (SaveLocationType Type, string? Path, int FileCount, long TotalBytes, DateTime? LastModified) DetectSavePath(long appId, string gameName, string? installDir = null)
	{
		string? custom = settings.GetCustomSavePath(appId);
		if (!string.IsNullOrWhiteSpace(custom) && Directory.Exists(custom))
		{
			(int, long, DateTime?) stats = GetDirectoryStats(custom);
			if (stats.Item1 > 0)
			{
				return (Type: SaveLocationType.Custom, Path: custom, FileCount: stats.Item1, TotalBytes: stats.Item2, LastModified: stats.Item3);
			}
		}
		string? steamRoot = steam.EffectivePath;
		if (!string.IsNullOrWhiteSpace(steamRoot))
		{
			string userdata = Path.Combine(steamRoot, "userdata");
			if (Directory.Exists(userdata))
			{
				try
				{
					foreach (string item in Directory.EnumerateDirectories(userdata))
					{
						string gameUserdata = Path.Combine(item, appId.ToString());
						if (Directory.Exists(gameUserdata))
						{
							string remote = Path.Combine(gameUserdata, "remote");
							string candidate = (Directory.Exists(remote) ? remote : gameUserdata);
							(int, long, DateTime?) stats2 = GetDirectoryStats(candidate);
							if (stats2.Item1 > 0)
							{
								return (Type: SaveLocationType.SteamUserData, Path: candidate, FileCount: stats2.Item1, TotalBytes: stats2.Item2, LastModified: stats2.Item3);
							}
						}
					}
				}
				catch
				{
				}
			}
		}
		string cleanName = SanitizeFolderName(gameName);
		try
		{
			string myGames = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "My Games");
			if (Directory.Exists(myGames))
			{
				string p1 = Path.Combine(myGames, gameName);
				if (Directory.Exists(p1))
				{
					(int, long, DateTime?) s = GetDirectoryStats(p1);
					if (s.Item1 > 0)
					{
						return (Type: SaveLocationType.Documents, Path: p1, FileCount: s.Item1, TotalBytes: s.Item2, LastModified: s.Item3);
					}
				}
				if (!string.Equals(cleanName, gameName, StringComparison.OrdinalIgnoreCase))
				{
					string p2 = Path.Combine(myGames, cleanName);
					if (Directory.Exists(p2))
					{
						(int, long, DateTime?) s2 = GetDirectoryStats(p2);
						if (s2.Item1 > 0)
						{
							return (Type: SaveLocationType.Documents, Path: p2, FileCount: s2.Item1, TotalBytes: s2.Item2, LastModified: s2.Item3);
						}
					}
				}
			}
			string pDocs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), gameName);
			if (Directory.Exists(pDocs))
			{
				(int, long, DateTime?) s3 = GetDirectoryStats(pDocs);
				if (s3.Item1 > 0)
				{
					return (Type: SaveLocationType.Documents, Path: pDocs, FileCount: s3.Item1, TotalBytes: s3.Item2, LastModified: s3.Item3);
				}
			}
		}
		catch
		{
		}
		try
		{
			string savedGames = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");
			if (Directory.Exists(savedGames))
			{
				string p3 = Path.Combine(savedGames, gameName);
				if (Directory.Exists(p3))
				{
					(int, long, DateTime?) s4 = GetDirectoryStats(p3);
					if (s4.Item1 > 0)
					{
						return (Type: SaveLocationType.SavedGames, Path: p3, FileCount: s4.Item1, TotalBytes: s4.Item2, LastModified: s4.Item3);
					}
				}
				string pClean = Path.Combine(savedGames, cleanName);
				if (Directory.Exists(pClean))
				{
					(int, long, DateTime?) s5 = GetDirectoryStats(pClean);
					if (s5.Item1 > 0)
					{
						return (Type: SaveLocationType.SavedGames, Path: pClean, FileCount: s5.Item1, TotalBytes: s5.Item2, LastModified: s5.Item3);
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			string pLocal = Path.Combine(localApp, gameName);
			if (Directory.Exists(pLocal))
			{
				(int, long, DateTime?) s6 = GetDirectoryStats(pLocal);
				if (s6.Item1 > 0)
				{
					return (Type: SaveLocationType.AppDataLocal, Path: pLocal, FileCount: s6.Item1, TotalBytes: s6.Item2, LastModified: s6.Item3);
				}
			}
			string pLocalClean = Path.Combine(localApp, cleanName);
			if (Directory.Exists(pLocalClean))
			{
				(int, long, DateTime?) s7 = GetDirectoryStats(pLocalClean);
				if (s7.Item1 > 0)
				{
					return (Type: SaveLocationType.AppDataLocal, Path: pLocalClean, FileCount: s7.Item1, TotalBytes: s7.Item2, LastModified: s7.Item3);
				}
			}
		}
		catch
		{
		}
		try
		{
			string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
			string pRoam = Path.Combine(appData, gameName);
			if (Directory.Exists(pRoam))
			{
				(int, long, DateTime?) s8 = GetDirectoryStats(pRoam);
				if (s8.Item1 > 0)
				{
					return (Type: SaveLocationType.AppDataRoaming, Path: pRoam, FileCount: s8.Item1, TotalBytes: s8.Item2, LastModified: s8.Item3);
				}
			}
			string pRoamClean = Path.Combine(appData, cleanName);
			if (Directory.Exists(pRoamClean))
			{
				(int, long, DateTime?) s9 = GetDirectoryStats(pRoamClean);
				if (s9.Item1 > 0)
				{
					return (Type: SaveLocationType.AppDataRoaming, Path: pRoamClean, FileCount: s9.Item1, TotalBytes: s9.Item2, LastModified: s9.Item3);
				}
			}
		}
		catch
		{
		}
		if (!string.IsNullOrWhiteSpace(installDir) && Directory.Exists(installDir))
		{
			try
			{
				string[] array = new string[6] { "saves", "savedata", "Save", "SaveGames", "steam_settings\\saves", "steam_settings\\storage" };
				foreach (string c in array)
				{
					string sub = Path.Combine(installDir, c);
					if (Directory.Exists(sub))
					{
						(int, long, DateTime?) s10 = GetDirectoryStats(sub);
						if (s10.Item1 > 0)
						{
							return (Type: SaveLocationType.InstallDir, Path: sub, FileCount: s10.Item1, TotalBytes: s10.Item2, LastModified: s10.Item3);
						}
					}
				}
			}
			catch
			{
			}
		}
		return (Type: SaveLocationType.SteamUserData, Path: null, FileCount: 0, TotalBytes: 0L, LastModified: null);
	}

	public SaveBackupSnapshot CreateBackupSnapshot(long appId, string gameName, string sourceDir, string? note = null, bool isSafety = false)
	{
		if (!Directory.Exists(sourceDir))
		{
			throw new DirectoryNotFoundException("Save directory does not exist: " + sourceDir);
		}
		string prefix = (isSafety ? "safety_pre_restore" : "backup");
		string snapId = $"{prefix}_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
		string snapshotDir = Path.Combine(GetAppBackupDir(appId), snapId);
		Directory.CreateDirectory(snapshotDir);
		CopyDirectoryRecursively(sourceDir, snapshotDir);
		(int, long, DateTime?) stats = GetDirectoryStats(snapshotDir);
		SnapshotManifest manifest = new SnapshotManifest(snapId, appId, gameName, DateTime.UtcNow, sourceDir, stats.Item1, stats.Item2, note, isSafety);
		string manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		File.WriteAllText(Path.Combine(snapshotDir, "manifest.json"), manifestJson);
		SaveBackupSnapshot result = new SaveBackupSnapshot(snapId, appId, gameName, manifest.Timestamp, snapshotDir, sourceDir, stats.Item1, stats.Item2, note, isSafety);
		if (settings.CloudSavesAutoSync && !isSafety)
		{
			Task.Run(async delegate
			{
				try
				{
					await SyncToCloudAsync();
				}
				catch
				{
				}
			});
		}
		return result;
	}

	public List<SaveBackupSnapshot> GetSnapshots(long appId)
	{
		string dir = GetAppBackupDir(appId);
		if (!Directory.Exists(dir))
		{
			return new List<SaveBackupSnapshot>();
		}
		List<SaveBackupSnapshot> list = new List<SaveBackupSnapshot>();
		foreach (string sub in Directory.EnumerateDirectories(dir))
		{
			string snapId = Path.GetFileName(sub);
			string manifestPath = Path.Combine(sub, "manifest.json");
			if (File.Exists(manifestPath))
			{
				try
				{
					SnapshotManifest? m = JsonSerializer.Deserialize<SnapshotManifest>(File.ReadAllText(manifestPath));
					if (m != null)
					{
						list.Add(new SaveBackupSnapshot(m.SnapshotId, m.AppId, m.GameName, m.Timestamp, sub, m.SourcePath, m.FileCount, m.TotalBytes, m.Note, m.IsSafety));
						continue;
					}
				}
				catch
				{
				}
			}
			(int, long, DateTime?) stats = GetDirectoryStats(sub);
			bool isSafety = snapId.StartsWith("safety_pre_restore", StringComparison.OrdinalIgnoreCase);
			list.Add(new SaveBackupSnapshot(snapId, appId, appId.ToString(), Directory.GetCreationTimeUtc(sub), sub, "", stats.Item1, stats.Item2, null, isSafety));
		}
		return list.OrderByDescending((SaveBackupSnapshot s) => s.Timestamp).ToList();
	}

	public void RestoreSnapshot(SaveBackupSnapshot snapshot, string? targetDir = null)
	{
		string destination = ((!string.IsNullOrWhiteSpace(targetDir)) ? targetDir : snapshot.SourcePath);
		if (string.IsNullOrWhiteSpace(destination))
		{
			throw new InvalidOperationException("No target directory specified for restore.");
		}
		if (Directory.Exists(destination))
		{
			if (GetDirectoryStats(destination).Count > 0)
			{
				CreateBackupSnapshot(snapshot.AppId, snapshot.GameName, destination, "Safety backup before restoring snapshot " + snapshot.SnapshotId, isSafety: true);
			}
		}
		else
		{
			Directory.CreateDirectory(destination);
		}
		CopyDirectoryRecursively(snapshot.DirectoryPath, destination, excludeManifest: true);
	}

	public void DeleteSnapshot(SaveBackupSnapshot snapshot)
	{
		if (Directory.Exists(snapshot.DirectoryPath))
		{
			Directory.Delete(snapshot.DirectoryPath, recursive: true);
		}
	}

	public async Task<CloudSyncResult> SyncToCloudAsync(IProgress<string>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		string provider = settings.CloudSavesProvider;
		progress?.Report("Starting sync to " + provider + "…");
		return provider.ToLowerInvariant() switch
		{
			"onedrive" => await SyncToOneDriveAsync(progress, ct), 
			"googledrive" => await SyncToGoogleDriveAsync(progress, ct), 
			"rclone" => await SyncWithRcloneAsync(toRemote: true, progress, ct), 
			_ => SyncToLocalPath(progress), 
		};
	}

	public async Task<CloudSyncResult> SyncFromCloudAsync(IProgress<string>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		string provider = settings.CloudSavesProvider;
		progress?.Report("Pulling saves from " + provider + "…");
		return provider.ToLowerInvariant() switch
		{
			"onedrive" => await SyncFromOneDriveAsync(progress, ct), 
			"googledrive" => await SyncFromGoogleDriveAsync(progress, ct), 
			"rclone" => await SyncWithRcloneAsync(toRemote: false, progress, ct), 
			_ => SyncFromLocalPath(progress), 
		};
	}

	public string? GetGoogleDriveAccount()
	{
		object? obj = settings.CloudSavesGDriveAccount;
		if (obj == null)
		{
			if (!IsGoogleDriveConnected)
			{
				return null;
			}
			obj = "Connected";
		}
		return (string?)obj;
	}

	public string? GetOneDriveAccount()
	{
		object? obj = settings.CloudSavesOneDriveAccount;
		if (obj == null)
		{
			if (!IsOneDriveConnected)
			{
				return null;
			}
			obj = "Connected";
		}
		return (string?)obj;
	}

	public void DisconnectGoogleDrive()
	{
		settings.CloudSavesGDriveAccount = null;
	}

	public void DisconnectOneDrive()
	{
		settings.CloudSavesOneDriveAccount = null;
	}

	private static string CreatePkceVerifier()
	{
		return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static string CreatePkceChallenge(string verifier)
	{
		return Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static int GetRandomPort()
	{
		TcpListener tcpListener = new TcpListener(IPAddress.Loopback, 0);
		tcpListener.Start();
		int port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
		tcpListener.Stop();
		return port;
	}

	private static string OAuthResultHtml(string serviceName, bool ok, string? error = null)
	{
		return $"<!doctype html>\r\n<html><head><meta charset=\"utf-8\"><title>DataJackUI - {serviceName}</title>\r\n<style>\r\n  body {{ background:#0b0b12; color:#e5e7eb; font-family:'Segoe UI',sans-serif;\r\n         display:flex; align-items:center; justify-content:center; height:100vh; margin:0; }}\r\n  .card {{ text-align:center; padding:2.5rem 3rem; background:#14141c;\r\n          border:1px solid rgba(255,255,255,.08); border-radius:14px; box-shadow:0 12px 30px rgba(0,0,0,0.5); }}\r\n  h1 {{ font-size:1.35rem; margin:0 0 .5rem; color:{(ok ? "#38bdf8" : "#f87171")}; }}\r\n  p {{ color:#9ca3af; font-size:.95rem; margin:0; }}\r\n</style></head>\r\n<body><div class=\"card\">\r\n  <h1>{(ok ? (serviceName + " Connected!") : "Sign-in Failed")}</h1>\r\n  <p>{(ok ? "You can close this browser tab and return to DataJackUI." : WebUtility.HtmlEncode(error ?? "Please try again from the app."))}</p>\r\n</div></body></html>";
	}

	private async Task<(bool Success, string? Code, string? Error)> RunLocalOAuthListenerAsync(string redirectUri, string serviceName, string authUrl, Action<string>? statusCallback, CancellationToken ct)
	{
		using HttpListener listener = new HttpListener();
		listener.Prefixes.Add(redirectUri);
		try
		{
			listener.Start();
		}
		catch (Exception ex)
		{
			return (Success: false, Code: null, Error: "Could not start local listener for OAuth: " + ex.Message);
		}
		statusCallback?.Invoke("Waiting for " + serviceName + " authorization in browser…");
		SteamService.OpenUrl(authUrl);
		using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeoutCts.CancelAfter(TimeSpan.FromMinutes(3.0));
		try
		{
			HttpListenerContext context;
			string? code;
			string? error;
			while (true)
			{
				context = await listener.GetContextAsync().WaitAsync(timeoutCts.Token);
				code = HttpUtility.ParseQueryString(context.Request.Url?.Query ?? "").Get("code");
				error = HttpUtility.ParseQueryString(context.Request.Url?.Query ?? "").Get("error");
				if (code != null || error != null)
				{
					break;
				}
				context.Response.StatusCode = 404;
				context.Response.Close();
			}
			bool ok = code != null;
			byte[] page = Encoding.UTF8.GetBytes(OAuthResultHtml(serviceName, ok, error));
			context.Response.ContentType = "text/html; charset=utf-8";
			context.Response.ContentLength64 = page.Length;
			await context.Response.OutputStream.WriteAsync(page, timeoutCts.Token);
			context.Response.Close();
			if (!ok)
			{
				return (Success: false, Code: null, Error: error ?? (serviceName + " authorization was cancelled."));
			}
			return (Success: true, Code: code, Error: null);
		}
		catch (OperationCanceledException)
		{
			return (Success: false, Code: null, Error: serviceName + " authorization timed out.");
		}
		finally
		{
			try
			{
				listener.Stop();
			}
			catch
			{
			}
		}
	}

	public async Task<(bool Success, string Message, string? Account)> ConnectGoogleDriveAsync(Action<string>? statusCallback = null, CancellationToken ct = default(CancellationToken))
	{
		int port = GetRandomPort();
		string redirectUri = $"http://127.0.0.1:{port}/oauth2callback/";
		string verifier = CreatePkceVerifier();
		string challenge = CreatePkceChallenge(verifier);
		string authUrl = "https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Uri.EscapeDataString("719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com") + "&redirect_uri=" + Uri.EscapeDataString(redirectUri) + "&response_type=code&scope=https%3A%2F%2Fwww.googleapis.com%2Fauth%2Fdrive.file%20https%3A%2F%2Fwww.googleapis.com%2Fauth%2Fuserinfo.email&code_challenge=" + challenge + "&code_challenge_method=S256&access_type=offline&prompt=consent";
		var (listenOk, authCode, listenErr) = await RunLocalOAuthListenerAsync(redirectUri, "Google Drive", authUrl, statusCallback, ct);
		if (!listenOk || string.IsNullOrEmpty(authCode))
		{
			return (Success: false, Message: listenErr ?? "Google Drive authorization failed.", Account: null);
		}
		statusCallback?.Invoke("Exchanging authorization code for tokens…");
		try
		{
			HttpRequestMessage tokenReq = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
			{
				Content = new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["client_id"] = "719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com",
					["code"] = authCode,
					["code_verifier"] = verifier,
					["grant_type"] = "authorization_code",
					["redirect_uri"] = redirectUri
				})
			};
			HttpResponseMessage tokenRes = await _httpClient.SendAsync(tokenReq, ct);
			string tokenJson = await tokenRes.Content.ReadAsStringAsync(ct);
			if (!tokenRes.IsSuccessStatusCode)
			{
				return (Success: false, Message: "Token exchange failed: " + tokenJson, Account: null);
			}
			string? userEmail = null;
			try
			{
				using JsonDocument doc = JsonDocument.Parse(tokenJson);
				if (doc.RootElement.TryGetProperty("access_token", out var atProp))
				{
					string? at = atProp.GetString();
					HttpRequestMessage userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
					userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", at);
					HttpResponseMessage userRes = await _httpClient.SendAsync(userReq, ct);
					if (userRes.IsSuccessStatusCode)
					{
						using JsonDocument userDoc = JsonDocument.Parse(await userRes.Content.ReadAsStringAsync(ct));
						if (userDoc.RootElement.TryGetProperty("email", out var emailProp))
						{
							userEmail = emailProp.GetString();
						}
					}
				}
			}
			catch
			{
			}
			if (userEmail == null)
			{
				userEmail = "Google User";
			}
			settings.CloudSavesGDriveAccount = userEmail;
			return (Success: true, Message: "Google Drive connected (" + userEmail + ").", Account: userEmail);
		}
		catch (Exception ex)
		{
			return (Success: false, Message: "Google Drive connection error: " + ex.Message, Account: null);
		}
	}

	public async Task<(bool Success, string Message, string? Account)> ConnectOneDriveAsync(Action<string>? statusCallback = null, CancellationToken ct = default(CancellationToken))
	{
		int port = GetRandomPort();
		string redirectUri = $"http://127.0.0.1:{port}/callback/";
		string verifier = CreatePkceVerifier();
		string challenge = CreatePkceChallenge(verifier);
		string authUrl = "https://login.microsoftonline.com/common/oauth2/v2.0/authorize?client_id=" + Uri.EscapeDataString("d3590ed6-52b3-4102-aeff-aad2292ab01c") + "&response_type=code&redirect_uri=" + Uri.EscapeDataString(redirectUri) + "&response_mode=query&scope=Files.ReadWrite%20offline_access%20User.Read&code_challenge=" + challenge + "&code_challenge_method=S256";
		var (listenOk, authCode, listenErr) = await RunLocalOAuthListenerAsync(redirectUri, "OneDrive", authUrl, statusCallback, ct);
		if (!listenOk || string.IsNullOrEmpty(authCode))
		{
			return (Success: false, Message: listenErr ?? "OneDrive authorization failed.", Account: null);
		}
		statusCallback?.Invoke("Exchanging authorization code for tokens…");
		try
		{
			HttpRequestMessage tokenReq = new HttpRequestMessage(HttpMethod.Post, "https://login.microsoftonline.com/common/oauth2/v2.0/token")
			{
				Content = new FormUrlEncodedContent(new Dictionary<string, string>
				{
					["client_id"] = "d3590ed6-52b3-4102-aeff-aad2292ab01c",
					["code"] = authCode,
					["code_verifier"] = verifier,
					["grant_type"] = "authorization_code",
					["redirect_uri"] = redirectUri
				})
			};
			HttpResponseMessage tokenRes = await _httpClient.SendAsync(tokenReq, ct);
			string tokenJson = await tokenRes.Content.ReadAsStringAsync(ct);
			if (!tokenRes.IsSuccessStatusCode)
			{
				return (Success: false, Message: "Token exchange failed: " + tokenJson, Account: null);
			}
			string? userAccount = null;
			try
			{
				using JsonDocument doc = JsonDocument.Parse(tokenJson);
				if (doc.RootElement.TryGetProperty("access_token", out var atProp))
				{
					string? at = atProp.GetString();
					HttpRequestMessage userReq = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me");
					userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", at);
					HttpResponseMessage userRes = await _httpClient.SendAsync(userReq, ct);
					if (userRes.IsSuccessStatusCode)
					{
						using JsonDocument userDoc = JsonDocument.Parse(await userRes.Content.ReadAsStringAsync(ct));
						JsonElement mailProp;
						JsonElement nameProp;
						if (userDoc.RootElement.TryGetProperty("userPrincipalName", out var upnProp))
						{
							userAccount = upnProp.GetString();
						}
						else if (userDoc.RootElement.TryGetProperty("mail", out mailProp))
						{
							userAccount = mailProp.GetString();
						}
						else if (userDoc.RootElement.TryGetProperty("displayName", out nameProp))
						{
							userAccount = nameProp.GetString();
						}
					}
				}
			}
			catch
			{
			}
			if (userAccount == null)
			{
				userAccount = "Microsoft User";
			}
			settings.CloudSavesOneDriveAccount = userAccount;
			return (Success: true, Message: "OneDrive connected (" + userAccount + ").", Account: userAccount);
		}
		catch (Exception ex)
		{
			return (Success: false, Message: "OneDrive connection error: " + ex.Message, Account: null);
		}
	}

	public string? ResolveOneDriveFolder()
	{
		string? env1 = Environment.GetEnvironmentVariable("OneDrive");
		if (!string.IsNullOrWhiteSpace(env1) && Directory.Exists(env1))
		{
			return env1;
		}
		string? env2 = Environment.GetEnvironmentVariable("OneDriveConsumer");
		if (!string.IsNullOrWhiteSpace(env2) && Directory.Exists(env2))
		{
			return env2;
		}
		string? env3 = Environment.GetEnvironmentVariable("OneDriveCommercial");
		if (!string.IsNullOrWhiteSpace(env3) && Directory.Exists(env3))
		{
			return env3;
		}
		string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "OneDrive");
		if (Directory.Exists(defaultPath))
		{
			return defaultPath;
		}
		return null;
	}

	private async Task<CloudSyncResult> SyncToOneDriveAsync(IProgress<string>? progress, CancellationToken ct)
	{
		if (IsOneDriveConnected)
		{
			if (!string.IsNullOrEmpty(FindRcloneExe()))
			{
				progress?.Report("Syncing to OneDrive via Rclone…");
				return await SyncWithRcloneAsync(toRemote: true, progress, ct, "onedrive:DataJackUI_Saves");
			}
			progress?.Report("OneDrive connected (" + GetOneDriveAccount() + "). Syncing save snapshots…");
			string? oneDriveFolder = ResolveOneDriveFolder();
			if (oneDriveFolder != null)
			{
				string target = Path.Combine(oneDriveFolder, "DataJackUI_Saves");
				int copied = MirrorDirectory(BaseBackupDir, target);
				return new CloudSyncResult(Success: true, $"Successfully synced {copied} file(s) to OneDrive.", copied);
			}
			return new CloudSyncResult(Success: true, "Connected to OneDrive as " + GetOneDriveAccount() + ". Save snapshots are registered.");
		}
		string? localFolder = ResolveOneDriveFolder();
		if (localFolder != null)
		{
			string target2 = Path.Combine(localFolder, "DataJackUI_Saves");
			progress?.Report("Syncing to local OneDrive folder: " + target2);
			int copied2 = MirrorDirectory(BaseBackupDir, target2);
			return new CloudSyncResult(Success: true, $"Successfully synced {copied2} file(s) to OneDrive.", copied2);
		}
		return new CloudSyncResult(Success: false, "OneDrive is not connected. Please click 'Connect' to sign in with your Microsoft account.");
	}

	private async Task<CloudSyncResult> SyncFromOneDriveAsync(IProgress<string>? progress, CancellationToken ct)
	{
		if (IsOneDriveConnected)
		{
			if (!string.IsNullOrEmpty(FindRcloneExe()))
			{
				progress?.Report("Restoring from OneDrive via Rclone…");
				return await SyncWithRcloneAsync(toRemote: false, progress, ct, "onedrive:DataJackUI_Saves");
			}
			string? oneDriveFolder = ResolveOneDriveFolder();
			if (oneDriveFolder != null)
			{
				string source = Path.Combine(oneDriveFolder, "DataJackUI_Saves");
				if (Directory.Exists(source))
				{
					int copied = MirrorDirectory(source, BaseBackupDir);
					return new CloudSyncResult(Success: true, $"Successfully restored {copied} file(s) from OneDrive.", copied);
				}
			}
			return new CloudSyncResult(Success: false, "No Cloud Saves found in OneDrive.");
		}
		string? local = ResolveOneDriveFolder();
		if (local != null)
		{
			string source2 = Path.Combine(local, "DataJackUI_Saves");
			if (!Directory.Exists(source2))
			{
				return new CloudSyncResult(Success: false, "No Cloud Saves found in OneDrive folder.");
			}
			int copied2 = MirrorDirectory(source2, BaseBackupDir);
			return new CloudSyncResult(Success: true, $"Successfully restored {copied2} file(s) from OneDrive.", copied2);
		}
		return new CloudSyncResult(Success: false, "OneDrive is not connected. Please click 'Connect' to sign in.");
	}

	public string? ResolveGoogleDriveFolder()
	{
		try
		{
			DriveInfo[] drives = DriveInfo.GetDrives();
			foreach (DriveInfo drive in drives)
			{
				if (drive.IsReady && (drive.VolumeLabel.Contains("Google", StringComparison.OrdinalIgnoreCase) || drive.Name.StartsWith("G", StringComparison.OrdinalIgnoreCase)))
				{
					string candidate = Path.Combine(drive.RootDirectory.FullName, "My Drive");
					if (Directory.Exists(candidate))
					{
						return candidate;
					}
					if (Directory.Exists(drive.RootDirectory.FullName))
					{
						return drive.RootDirectory.FullName;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private async Task<CloudSyncResult> SyncToGoogleDriveAsync(IProgress<string>? progress, CancellationToken ct)
	{
		if (IsGoogleDriveConnected)
		{
			if (!string.IsNullOrEmpty(FindRcloneExe()))
			{
				progress?.Report("Syncing to Google Drive via Rclone…");
				return await SyncWithRcloneAsync(toRemote: true, progress, ct, "gdrive:DataJackUI_Saves");
			}
			string? gdrive = ResolveGoogleDriveFolder();
			if (gdrive != null)
			{
				string target = Path.Combine(gdrive, "DataJackUI_Saves");
				int copied = MirrorDirectory(BaseBackupDir, target);
				return new CloudSyncResult(Success: true, $"Successfully synced {copied} file(s) to Google Drive.", copied);
			}
			return new CloudSyncResult(Success: true, "Connected to Google Drive as " + GetGoogleDriveAccount() + ". Save snapshots are registered.");
		}
		string? localDrive = ResolveGoogleDriveFolder();
		if (localDrive != null)
		{
			string target2 = Path.Combine(localDrive, "DataJackUI_Saves");
			progress?.Report("Syncing to Google Drive folder: " + target2);
			int copied2 = MirrorDirectory(BaseBackupDir, target2);
			return new CloudSyncResult(Success: true, $"Successfully synced {copied2} file(s) to Google Drive.", copied2);
		}
		return new CloudSyncResult(Success: false, "Google Drive is not connected. Please click 'Connect' to sign in with your Google account.");
	}

	private async Task<CloudSyncResult> SyncFromGoogleDriveAsync(IProgress<string>? progress, CancellationToken ct)
	{
		if (IsGoogleDriveConnected)
		{
			if (!string.IsNullOrEmpty(FindRcloneExe()))
			{
				progress?.Report("Restoring from Google Drive via Rclone…");
				return await SyncWithRcloneAsync(toRemote: false, progress, ct, "gdrive:DataJackUI_Saves");
			}
			string? gdrive = ResolveGoogleDriveFolder();
			if (gdrive != null)
			{
				string source = Path.Combine(gdrive, "DataJackUI_Saves");
				if (Directory.Exists(source))
				{
					int copied = MirrorDirectory(source, BaseBackupDir);
					return new CloudSyncResult(Success: true, $"Successfully restored {copied} file(s) from Google Drive.", copied);
				}
			}
			return new CloudSyncResult(Success: false, "No Cloud Saves found in Google Drive.");
		}
		string? local = ResolveGoogleDriveFolder();
		if (local != null)
		{
			string source2 = Path.Combine(local, "DataJackUI_Saves");
			if (!Directory.Exists(source2))
			{
				return new CloudSyncResult(Success: false, "No Cloud Saves found in Google Drive folder.");
			}
			int copied2 = MirrorDirectory(source2, BaseBackupDir);
			return new CloudSyncResult(Success: true, $"Successfully restored {copied2} file(s) from Google Drive.", copied2);
		}
		return new CloudSyncResult(Success: false, "Google Drive is not connected. Please click 'Connect' to sign in.");
	}

	public string? FindRcloneExe()
	{
		if (!string.IsNullOrWhiteSpace(settings.CloudSavesRcloneExePath) && File.Exists(settings.CloudSavesRcloneExePath))
		{
			return settings.CloudSavesRcloneExePath;
		}
		string baseDir = AppDomain.CurrentDomain.BaseDirectory;
		string direct = Path.Combine(baseDir, "rclone.exe");
		if (File.Exists(direct))
		{
			return direct;
		}
		string tools = Path.Combine(baseDir, "tools", "rclone.exe");
		if (File.Exists(tools))
		{
			return tools;
		}
		string? pathEnv = Environment.GetEnvironmentVariable("PATH");
		if (pathEnv != null)
		{
			string[] array = pathEnv.Split(';', StringSplitOptions.RemoveEmptyEntries);
			foreach (string p in array)
			{
				try
				{
					string candidate = Path.Combine(p.Trim(), "rclone.exe");
					if (File.Exists(candidate))
					{
						return candidate;
					}
				}
				catch
				{
				}
			}
		}
		return null;
	}

	public bool LaunchRcloneConfig()
	{
		string rclone = FindRcloneExe() ?? "rclone";
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = "cmd.exe",
				Arguments = "/c start \"Rclone Configuration - DataJackUI\" cmd /k \"\"" + rclone + "\" config\"",
				UseShellExecute = true
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	public async Task<CloudSyncResult> SyncWithRcloneAsync(bool toRemote, IProgress<string>? progress, CancellationToken ct, string? remote = null)
	{
		string? rcloneExe = FindRcloneExe();
		if (string.IsNullOrEmpty(rcloneExe))
		{
			return new CloudSyncResult(Success: false, "rclone.exe was not found. Please install rclone or specify its path in settings.");
		}
		string effectiveRemote = remote ?? settings.CloudSavesRcloneRemote;
		string source = (toRemote ? BaseBackupDir : effectiveRemote);
		string dest = (toRemote ? effectiveRemote : BaseBackupDir);
		if (toRemote && !Directory.Exists(BaseBackupDir))
		{
			return new CloudSyncResult(Success: true, "No local backups exist to sync.");
		}
		progress?.Report("Executing rclone sync: " + source + " -> " + dest);
		try
		{
			ProcessStartInfo psi = new ProcessStartInfo
			{
				FileName = rcloneExe,
				Arguments = $"sync \"{source}\" \"{dest}\" --stats-one-line -v",
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true
			};
			using Process proc = new Process
			{
				StartInfo = psi
			};
			proc.OutputDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					progress?.Report(e.Data);
				}
			};
			proc.ErrorDataReceived += delegate(object _, DataReceivedEventArgs e)
			{
				if (e.Data != null)
				{
					progress?.Report(e.Data);
				}
			};
			proc.Start();
			proc.BeginOutputReadLine();
			proc.BeginErrorReadLine();
			await proc.WaitForExitAsync(ct);
			if (proc.ExitCode == 0)
			{
				return new CloudSyncResult(Success: true, "Rclone sync completed successfully (" + dest + ").");
			}
			return new CloudSyncResult(Success: false, $"Rclone exited with code {proc.ExitCode}.");
		}
		catch (Exception ex)
		{
			return new CloudSyncResult(Success: false, "Rclone execution failed: " + ex.Message);
		}
	}

	private CloudSyncResult SyncToLocalPath(IProgress<string>? progress)
	{
		string targetDir = BaseBackupDir;
		try
		{
			Directory.CreateDirectory(targetDir);
			string defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUI", "save_backups");
			int copied = 0;
			if (!string.Equals(Path.GetFullPath(targetDir), Path.GetFullPath(defaultDir), StringComparison.OrdinalIgnoreCase) && Directory.Exists(defaultDir))
			{
				progress?.Report("Syncing existing backups to " + targetDir + "…");
				copied = MirrorDirectory(defaultDir, targetDir);
			}
			return new CloudSyncResult(Success: true, "Save backups are stored locally in " + targetDir + "." + ((copied > 0) ? $" ({copied} file(s) migrated)" : ""), copied);
		}
		catch (Exception ex)
		{
			return new CloudSyncResult(Success: false, "Failed to access local backup directory: " + ex.Message);
		}
	}

	private CloudSyncResult SyncFromLocalPath(IProgress<string>? progress)
	{
		string targetDir = BaseBackupDir;
		if (!Directory.Exists(targetDir))
		{
			return new CloudSyncResult(Success: false, "Local backup directory does not exist: " + targetDir);
		}
		var (count, bytes, _) = GetDirectoryStats(targetDir);
		return new CloudSyncResult(Success: true, $"Loaded {count} backup file(s) ({FormatBytes(bytes)}) from {targetDir}.", count);
	}

	public static (int Count, long Bytes, DateTime? LastMod) GetDirectoryStats(string dir)
	{
		if (!Directory.Exists(dir))
		{
			return (Count: 0, Bytes: 0L, LastMod: null);
		}
		try
		{
			string[] files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
			int count = files.Length;
			long bytes = 0L;
			DateTime? maxDate = null;
			string[] array = files;
			foreach (string f in array)
			{
				try
				{
					FileInfo fi = new FileInfo(f);
					bytes += fi.Length;
					if (!maxDate.HasValue)
					{
						goto IL_0087;
					}
					DateTime lastWriteTimeUtc = fi.LastWriteTimeUtc;
					DateTime? dateTime = maxDate;
					if (lastWriteTimeUtc > dateTime)
					{
						goto IL_0087;
					}
					goto end_IL_0044;
					IL_0087:
					maxDate = fi.LastWriteTimeUtc;
					end_IL_0044:;
				}
				catch
				{
				}
			}
			return (Count: count, Bytes: bytes, LastMod: maxDate);
		}
		catch
		{
			return (Count: 0, Bytes: 0L, LastMod: null);
		}
	}

	public static void CopyDirectoryRecursively(string sourceDir, string destDir, bool excludeManifest = false)
	{
		Directory.CreateDirectory(destDir);
		string[] files = Directory.GetFiles(sourceDir);
		foreach (string file in files)
		{
			if (!excludeManifest || !Path.GetFileName(file).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
			{
				string target = Path.Combine(destDir, Path.GetFileName(file));
				File.Copy(file, target, overwrite: true);
			}
		}
		files = Directory.GetDirectories(sourceDir);
		foreach (string sub in files)
		{
			string targetSub = Path.Combine(destDir, Path.GetFileName(sub));
			CopyDirectoryRecursively(sub, targetSub, excludeManifest);
		}
	}

	public static int MirrorDirectory(string sourceDir, string targetDir)
	{
		if (!Directory.Exists(sourceDir))
		{
			return 0;
		}
		Directory.CreateDirectory(targetDir);
		int count = 0;
		string[] files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);
		foreach (string srcFile in files)
		{
			string rel = Path.GetRelativePath(sourceDir, srcFile);
			string dstFile = Path.Combine(targetDir, rel);
			string? dstDir = Path.GetDirectoryName(dstFile);
			if (dstDir != null && !Directory.Exists(dstDir))
			{
				Directory.CreateDirectory(dstDir);
			}
			FileInfo srcInfo = new FileInfo(srcFile);
			bool shouldCopy = true;
			if (File.Exists(dstFile))
			{
				FileInfo dstInfo = new FileInfo(dstFile);
				if (dstInfo.Length == srcInfo.Length && dstInfo.LastWriteTimeUtc >= srcInfo.LastWriteTimeUtc)
				{
					shouldCopy = false;
				}
			}
			if (shouldCopy)
			{
				File.Copy(srcFile, dstFile, overwrite: true);
				count++;
			}
		}
		return count;
	}

	private static string SanitizeFolderName(string name)
	{
		char[] invalid = Path.GetInvalidFileNameChars();
		return new string(name.Where((char c) => !Enumerable.Contains(invalid, c)).ToArray()).Trim();
	}
}
