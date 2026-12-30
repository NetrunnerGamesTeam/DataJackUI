using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Windows;
using System.Windows.Threading;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using Microsoft.Win32;

namespace DataJackUIGui.Services;

public class AuthService
{
	internal static string AuthFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "auth.dat");

	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30.0)
	};

	private readonly SemaphoreSlim _refreshLock = new SemaphoreSlim(1, 1);

	private string? _accessToken;

	private string? _refreshToken;

	private DateTimeOffset _expiresAt;

	private string? _cachedClientId;

	public const string GoogleClientId = "719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com";

	private const byte PayloadVersion = 1;

	private static readonly byte[] AppSalt = "DataJackUI.SecureVault.v1"u8.ToArray();

	private static readonly byte[] DpapiInfo = "DataJackUI.DpapiEntropy.v1"u8.ToArray();

	public string? DisplayName { get; private set; }

	public string? Username { get; private set; }

	public string? UserId { get; private set; }

	public string? Email { get; private set; }

	public string? AvatarUrl { get; private set; }

	public string? DiscordId { get; private set; }

	public string? Provider { get; private set; }

	public UserEntitlement CurrentEntitlement { get; private set; } = new UserEntitlement();

	public bool IsOwner
	{
		get
		{
			if (!CurrentEntitlement.EffectiveIsOwner && !AppConfig.IsOwnerDiscordId(DiscordId))
			{
				return AppConfig.IsOwnerDiscordId(UserId);
			}
			return true;
		}
	}

	public bool IsBanned => CurrentEntitlement.IsBanned;

	public bool IsSignedIn
	{
		get
		{
			if (string.IsNullOrEmpty(_refreshToken))
			{
				return !string.IsNullOrEmpty(_accessToken);
			}
			return true;
		}
	}

	public bool IsGuest => !IsSignedIn;

	public bool IsBotProvisioned
	{
		get
		{
			if (IsSignedIn)
			{
				return Email?.EndsWith("@auth.netrungames.workers.dev", StringComparison.OrdinalIgnoreCase) ?? false;
			}
			return false;
		}
	}

	public event Action? AuthStateChanged;

	public bool IsAppAllowed(long appid)
	{
		if (!IsOwner)
		{
			return CurrentEntitlement.IsAppAllowed(appid);
		}
		return true;
	}

	public async Task<bool> InitializeAsync()
	{
		StoredAuth? stored = LoadStored();
		if (stored == null || (string.IsNullOrEmpty(stored.RefreshToken) && string.IsNullOrEmpty(stored.AccessToken)))
		{
			return false;
		}
		_accessToken = stored.AccessToken;
		_refreshToken = stored.RefreshToken;
		_expiresAt = stored.ExpiresAt;
		Username = stored.Username;
		DisplayName = stored.Username;
		UserId = stored.UserId;
		AvatarUrl = stored.AvatarUrl;
		Email = null;
		DiscordId = stored.DiscordId;
		Provider = stored.Provider;
		NotifyAuthStateChanged();
		bool isOtp = string.Equals(Provider, "otp", StringComparison.OrdinalIgnoreCase);
		if (_expiresAt > DateTimeOffset.UtcNow.AddMinutes(2.0))
		{
			try
			{
				if (!(await VerifyServerMembershipAsync()))
				{
					return false;
				}
				if (string.IsNullOrEmpty(DiscordId))
				{
					await RefreshEntitlementsAsync();
				}
			}
			catch
			{
			}
			NotifyAuthStateChanged();
			return true;
		}
		if (string.IsNullOrEmpty(_refreshToken))
		{
			ClearSession();
			NotifyAuthStateChanged();
			return false;
		}
		try
		{
			if (!isOtp)
			{
				await RefreshAsync();
			}
			try
			{
				if (!(await VerifyServerMembershipAsync()))
				{
					return false;
				}
			}
			catch
			{
			}
			NotifyAuthStateChanged();
			return true;
		}
		catch (HttpRequestException)
		{
			NotifyAuthStateChanged();
			return true;
		}
		catch (TaskCanceledException)
		{
			NotifyAuthStateChanged();
			return true;
		}
		catch (Exception)
		{
			ClearSession();
			NotifyAuthStateChanged();
			return false;
		}
	}

	private bool IsGoogleSession()
	{
		if (string.Equals(Provider, "google", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (string.Equals(Provider, "discord", StringComparison.OrdinalIgnoreCase) || string.Equals(Provider, "otp", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (string.IsNullOrEmpty(DiscordId))
		{
			string? accessToken = _accessToken;
			if (accessToken == null || !accessToken.StartsWith("ya29.", StringComparison.Ordinal))
			{
				string? refreshToken = _refreshToken;
				if (refreshToken == null || !refreshToken.StartsWith("1//", StringComparison.Ordinal))
				{
					return !(_accessToken?.StartsWith("eyJ", StringComparison.Ordinal) ?? false);
				}
			}
			return true;
		}
		return false;
	}

	public async Task<string> GetDiscordClientIdAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!string.IsNullOrEmpty(_cachedClientId))
		{
			return _cachedClientId;
		}
		try
		{
			HttpResponseMessage res = await _http.GetAsync("https://auth.netrungames.workers.dev/api/login".Replace("/api/login", "") + "/api/config", ct);
			if (res.IsSuccessStatusCode)
			{
				using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
				if (doc.RootElement.TryGetProperty("client_id", out var idProp))
				{
					_cachedClientId = ((idProp.ValueKind == JsonValueKind.String) ? idProp.GetString() : idProp.ToString());
					if (!string.IsNullOrEmpty(_cachedClientId))
					{
						return _cachedClientId;
					}
				}
			}
		}
		catch
		{
		}
		return "1553794813411721216";
	}

	public Task<bool> VerifyServerMembershipAsync(CancellationToken ct = default(CancellationToken))
	{
		return VerifyServerMembershipAsync(allowRefreshRetry: true, ct);
	}

	private async Task<bool> VerifyServerMembershipAsync(bool allowRefreshRetry, CancellationToken ct)
	{
		if (!IsSignedIn || string.IsNullOrEmpty(_accessToken))
		{
			return false;
		}
		bool isGoogle = IsGoogleSession();
		try
		{
			string verifyPayload = (isGoogle ? JsonSerializer.Serialize(new
			{
				access_token = _accessToken,
				user_id = UserId,
				provider = "google"
			}) : JsonSerializer.Serialize(new
			{
				access_token = _accessToken,
				discord_id = DiscordId,
				provider = "discord"
			}));
			HttpRequestMessage verifyReq = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/api/login".Replace("/api/login", "") + "/api/verify")
			{
				Content = new StringContent(verifyPayload, Encoding.UTF8, "application/json")
			};
			HttpResponseMessage res = await _http.SendAsync(verifyReq, ct);
			if (!res.IsSuccessStatusCode)
			{
				int code = (int)res.StatusCode;
				if (code >= 500 || code == 429)
				{
					return true;
				}
				if (allowRefreshRetry && !string.IsNullOrEmpty(_refreshToken) && !string.Equals(Provider, "otp", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						await RefreshAsync();
						return await VerifyServerMembershipAsync(allowRefreshRetry: false, ct);
					}
					catch (HttpRequestException)
					{
						return true;
					}
					catch (TaskCanceledException)
					{
						return true;
					}
					catch
					{
					}
				}
				SignOut();
				return false;
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			JsonElement root = doc.RootElement;
			if (!root.TryGetProperty("valid", out var validProp) || !validProp.GetBoolean())
			{
				JsonElement rProp;
				string? reason = ((root.TryGetProperty("reason", out rProp) && rProp.ValueKind == JsonValueKind.String) ? rProp.GetString() : null);
				bool flag = ((reason == "not_in_server" || reason == "user_mismatch") ? true : false);
				if (!flag && allowRefreshRetry && !string.IsNullOrEmpty(_refreshToken) && !string.Equals(Provider, "otp", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						await RefreshAsync();
						return await VerifyServerMembershipAsync(allowRefreshRetry: false, ct);
					}
					catch (HttpRequestException)
					{
						return true;
					}
					catch (TaskCanceledException)
					{
						return true;
					}
					catch
					{
					}
				}
				SignOut();
				return false;
			}
			if (!isGoogle && root.TryGetProperty("user_id", out var userIdProp))
			{
				string? newDiscordId = ((userIdProp.ValueKind == JsonValueKind.String) ? userIdProp.GetString() : userIdProp.ToString());
				if (!string.IsNullOrEmpty(newDiscordId) && newDiscordId != DiscordId)
				{
					DiscordId = newDiscordId;
					SaveStored(new StoredAuth
					{
						RefreshToken = (_refreshToken ?? ""),
						AccessToken = (_accessToken ?? ""),
						ExpiresAt = _expiresAt,
						Username = Username,
						UserId = UserId,
						AvatarUrl = AvatarUrl,
						DiscordId = DiscordId,
						Provider = (Provider ?? "discord")
					});
				}
			}
			if (root.TryGetProperty("is_owner", out var isOwnerProp) && (isOwnerProp.ValueKind == JsonValueKind.True || isOwnerProp.ValueKind == JsonValueKind.False))
			{
				bool isOwner = isOwnerProp.GetBoolean();
				JsonElement tierProp;
				string tier = ((root.TryGetProperty("tier", out tierProp) && tierProp.ValueKind == JsonValueKind.String) ? (tierProp.GetString() ?? "single") : "single");
				JsonElement bannedProp;
				bool isBanned = root.TryGetProperty("is_banned", out bannedProp) && bannedProp.ValueKind == JsonValueKind.True;
				CurrentEntitlement = new UserEntitlement
				{
					DiscordId = (DiscordId ?? ""),
					IsOwner = isOwner,
					IsBanned = isBanned,
					Tier = (isOwner ? "premium" : tier)
				};
			}
			await RefreshEntitlementsAsync(ct);
			return true;
		}
		catch
		{
			return true;
		}
	}

	public async Task RefreshEntitlementsAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!IsSignedIn || string.IsNullOrEmpty(_accessToken))
		{
			return;
		}
		try
		{
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://auth.netrungames.workers.dev/api/entitlements");
			req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
			HttpResponseMessage res = await _http.SendAsync(req, ct);
			if (res.IsSuccessStatusCode)
			{
				UserEntitlement? ent = JsonSerializer.Deserialize<UserEntitlement>(await res.Content.ReadAsStringAsync(ct));
				if (ent is not null)
				{
					CurrentEntitlement = ent;
					NotifyAuthStateChanged();
				}
			}
		}
		catch (Exception)
		{
		}
	}

	public async Task SignInWithOtpAsync(string otpCode, CancellationToken ct = default(CancellationToken))
	{
		string cleanOtp = (otpCode ?? "").Trim();
		if (cleanOtp.Length != 6)
		{
			throw new AuthException("Please enter all 6 digits of the OTP code.");
		}
		string machineId = GetMachineId();
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/api/auth/otp/verify")
		{
			Content = new StringContent(JsonSerializer.Serialize(new
			{
				otp = cleanOtp,
				machine_id = machineId
			}), Encoding.UTF8, "application/json")
		};
		HttpResponseMessage res = await _http.SendAsync(req, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		if (!res.IsSuccessStatusCode)
		{
			try
			{
				using JsonDocument errDoc = JsonDocument.Parse(body);
				if (errDoc.RootElement.TryGetProperty("error", out var errProp))
				{
					throw new AuthException(errProp.GetString() ?? "Invalid OTP code.");
				}
			}
			catch (AuthException)
			{
				throw;
			}
			catch
			{
			}
			throw new AuthException("Verification failed: " + body);
		}
		using JsonDocument doc = JsonDocument.Parse(body);
		JsonElement root = doc.RootElement;
		JsonElement atProp;
		string accessToken = (root.TryGetProperty("access_token", out atProp) ? (atProp.GetString() ?? "") : "");
		JsonElement rtProp;
		string refreshToken = (root.TryGetProperty("refresh_token", out rtProp) ? (rtProp.GetString() ?? "") : accessToken);
		if (string.IsNullOrEmpty(accessToken))
		{
			throw new AuthException("Invalid token response from Netrunner auth node.");
		}
		string? uName = null;
		string? uId = null;
		string tier = "single";
		bool isBanned = false;
		if (root.TryGetProperty("user", out var uObj) && uObj.ValueKind == JsonValueKind.Object)
		{
			if (uObj.TryGetProperty("username", out var unProp))
			{
				uName = unProp.GetString();
			}
			if (uObj.TryGetProperty("id", out var idProp))
			{
				uId = idProp.GetString();
			}
			if (uObj.TryGetProperty("tier", out var tierProp))
			{
				tier = tierProp.GetString() ?? "single";
			}
			if (uObj.TryGetProperty("is_banned", out var banProp))
			{
				isBanned = banProp.GetBoolean();
			}
		}
		_accessToken = accessToken;
		_refreshToken = refreshToken;
		_expiresAt = DateTimeOffset.UtcNow.AddDays(30.0);
		DisplayName = uName ?? "Netrunner Operator";
		Username = uName ?? "Netrunner Operator";
		UserId = uId ?? Guid.NewGuid().ToString("N");
		DiscordId = null;
		Provider = "otp";
		CurrentEntitlement = new UserEntitlement
		{
			DiscordId = "",
			Tier = tier,
			IsOwner = false,
			IsBanned = isBanned
		};
		SaveStored(new StoredAuth
		{
			RefreshToken = _refreshToken,
			AccessToken = _accessToken,
			ExpiresAt = _expiresAt,
			Username = Username,
			UserId = UserId,
			AvatarUrl = null,
			DiscordId = null,
			Provider = "otp"
		});
		await RefreshEntitlementsAsync(ct);
		NotifyAuthStateChanged();
	}

	public async Task SignInAsync(CancellationToken ct = default(CancellationToken))
	{
		string code;
		try
		{
			code = await GetDiscordIpcCodeAsync(ct);
		}
		catch (OperationCanceledException) when (ct.IsCancellationRequested)
		{
			throw;
		}
		catch (AuthException)
		{
			await SignInWithDiscordBrowserAsync(ct);
			return;
		}
		await ExchangeCodeForSessionAsync(code, null, ct);
	}

	public async Task SignInWithDiscordBrowserAsync(CancellationToken ct = default(CancellationToken))
	{
		string clientId = await GetDiscordClientIdAsync(ct);
		if (string.IsNullOrEmpty(clientId))
		{
			clientId = "1553794813411721216";
		}
		using HttpListener listener = new HttpListener();
		listener.Prefixes.Add("http://localhost:53789/callback".TrimEnd('/') + "/");
		try
		{
			listener.Start();
		}
		catch (Exception ex)
		{
			throw new AuthException("Could not start local listener for Discord browser auth: " + ex.Message);
		}
		Process.Start(new ProcessStartInfo("https://discord.com/oauth2/authorize?client_id=" + Uri.EscapeDataString(clientId) + "&redirect_uri=" + Uri.EscapeDataString("http://localhost:53789/callback") + "&response_type=code&scope=identify%20email%20guilds")
		{
			UseShellExecute = true
		});
		await ExchangeCodeForSessionAsync(await WaitForCallbackAsync(listener, ct), "http://localhost:53789/callback", ct);
	}

	public async Task SignInWithGoogleAsync(CancellationToken ct = default(CancellationToken))
	{
		int port = GetRandomPort();
		string redirectUri = $"http://127.0.0.1:{port}/oauth2callback/";
		string verifier = CreateCodeVerifier();
		string challenge = CreateCodeChallenge(verifier);
		using HttpListener listener = new HttpListener();
		listener.Prefixes.Add(redirectUri);
		try
		{
			listener.Start();
		}
		catch (Exception ex)
		{
			throw new AuthException("Could not start local listener for Google auth: " + ex.Message);
		}
		SteamService.OpenUrl("https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Uri.EscapeDataString("719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com") + "&redirect_uri=" + Uri.EscapeDataString(redirectUri) + "&response_type=code&scope=https%3A%2F%2Fwww.googleapis.com%2Fauth%2Fuserinfo.email%20https%3A%2F%2Fwww.googleapis.com%2Fauth%2Fuserinfo.profile%20openid&code_challenge=" + challenge + "&code_challenge_method=S256&access_type=offline&prompt=consent");
		using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeoutCts.CancelAfter(TimeSpan.FromMinutes(3.0));
		string authCode;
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
			byte[] page = Encoding.UTF8.GetBytes(ResultPage(ok, error));
			context.Response.ContentType = "text/html; charset=utf-8";
			context.Response.ContentLength64 = page.Length;
			await context.Response.OutputStream.WriteAsync(page, timeoutCts.Token);
			context.Response.Close();
			if (!ok)
			{
				throw new AuthException(error ?? "Google authorization was cancelled.");
			}
			authCode = code!;
		}
		catch (OperationCanceledException)
		{
			throw new AuthException("Google authorization timed out.");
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
		var exchangePayload = new
		{
			client_id = "719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com",
			code = authCode,
			code_verifier = verifier,
			redirect_uri = redirectUri
		};
		HttpRequestMessage tokenReq = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/api/auth/google/exchange")
		{
			Content = new StringContent(JsonSerializer.Serialize(exchangePayload), Encoding.UTF8, "application/json")
		};
		HttpResponseMessage tokenRes = await _http.SendAsync(tokenReq, ct);
		string tokenJson = await tokenRes.Content.ReadAsStringAsync(ct);
		if (!tokenRes.IsSuccessStatusCode)
		{
			throw new AuthException("Google token exchange failed: " + tokenJson);
		}
		using JsonDocument doc = JsonDocument.Parse(tokenJson);
		JsonElement root = doc.RootElement;
		JsonElement atProp;
		string accessToken = (root.TryGetProperty("access_token", out atProp) ? (atProp.GetString() ?? "") : "");
		JsonElement rtProp;
		string refreshToken = (root.TryGetProperty("refresh_token", out rtProp) ? (rtProp.GetString() ?? "") : accessToken);
		JsonElement expProp;
		int exp;
		int expiresIn = ((root.TryGetProperty("expires_in", out expProp) && expProp.TryGetInt32(out exp)) ? exp : 3600);
		if (string.IsNullOrEmpty(accessToken))
		{
			throw new AuthException("Invalid token response from Google.");
		}
		string? userEmail = null;
		string? userName = null;
		string? userPicture = null;
		string? userId = null;
		if (root.TryGetProperty("user", out var uObj))
		{
			if (uObj.TryGetProperty("id", out var uid))
			{
				userId = uid.GetString();
			}
			if (uObj.TryGetProperty("email", out var uem))
			{
				userEmail = uem.GetString();
			}
			if (uObj.TryGetProperty("name", out var unm))
			{
				userName = unm.GetString();
			}
			if (uObj.TryGetProperty("picture", out var upic))
			{
				userPicture = upic.GetString();
			}
		}
		if (string.IsNullOrEmpty(userId))
		{
			try
			{
				HttpRequestMessage userReq = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
				userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
				HttpResponseMessage userRes = await _http.SendAsync(userReq, ct);
				if (userRes.IsSuccessStatusCode)
				{
					using JsonDocument userDoc = JsonDocument.Parse(await userRes.Content.ReadAsStringAsync(ct));
					JsonElement uRoot = userDoc.RootElement;
					if (uRoot.TryGetProperty("id", out var idProp))
					{
						userId = idProp.GetString();
					}
					if (uRoot.TryGetProperty("email", out var emailProp))
					{
						userEmail = emailProp.GetString();
					}
					if (uRoot.TryGetProperty("name", out var nameProp))
					{
						userName = nameProp.GetString();
					}
					if (uRoot.TryGetProperty("picture", out var picProp))
					{
						userPicture = picProp.GetString();
					}
				}
			}
			catch
			{
			}
		}
		_accessToken = accessToken;
		_refreshToken = ((!string.IsNullOrEmpty(refreshToken)) ? refreshToken : accessToken);
		_expiresAt = DateTimeOffset.UtcNow.AddSeconds(expiresIn);
		DisplayName = userName ?? userEmail ?? "Google User";
		Username = userName ?? ((userEmail?.Contains('@') ?? false) ? userEmail.Split('@')[0] : userEmail) ?? "Google User";
		UserId = userId ?? userEmail ?? Guid.NewGuid().ToString("N");
		Email = userEmail;
		AvatarUrl = userPicture;
		DiscordId = null;
		Provider = "google";
		CurrentEntitlement = new UserEntitlement
		{
			DiscordId = "",
			Tier = "single",
			IsOwner = false,
			IsBanned = false
		};
		SaveStored(new StoredAuth
		{
			RefreshToken = _refreshToken,
			AccessToken = _accessToken,
			ExpiresAt = _expiresAt,
			Username = Username,
			UserId = UserId,
			AvatarUrl = AvatarUrl,
			DiscordId = DiscordId,
			Provider = "google"
		});
		NotifyAuthStateChanged();
	}

	public async Task ExchangeCodeForSessionAsync(string code, string? redirectUri = null, CancellationToken ct = default(CancellationToken))
	{
		object payload = (string.IsNullOrEmpty(redirectUri) ? ((object)new { code }) : ((object)new
		{
			code = code,
			redirect_uri = redirectUri
		}));
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/api/login")
		{
			Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
		};
		HttpResponseMessage res = await _http.SendAsync(req, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		if (!res.IsSuccessStatusCode)
		{
			throw new AuthException("Auth exchange failed: " + body);
		}
		AuthSession session = JsonSerializer.Deserialize<AuthSession>(body) ?? throw new AuthException("Invalid session returned from auth worker.");
		ApplySession(session);
		await RefreshEntitlementsAsync(ct);
		NotifyAuthStateChanged();
	}

	private async Task<string> GetDiscordIpcCodeAsync(CancellationToken ct)
	{
		string clientId = await GetDiscordClientIdAsync(ct);
		if (string.IsNullOrEmpty(clientId))
		{
			clientId = "1553794813411721216";
		}
		NamedPipeClientStream? pipe = null;
		for (int i = 0; i < 10; i++)
		{
			NamedPipeClientStream p = new NamedPipeClientStream(".", $"discord-ipc-{i}", PipeDirection.InOut, PipeOptions.Asynchronous);
			try
			{
				await p.ConnectAsync(1000, ct);
				pipe = p;
			}
			catch
			{
				p.Dispose();
				continue;
			}
			break;
		}
		if (pipe == null)
		{
			throw new AuthException("Could not connect to Discord. Is the Discord desktop app running?");
		}
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(TimeSpan.FromMinutes(3.0));
		using (pipe)
		{
			try
			{
				await SendIpcMessageAsync(pipe, 0, JsonSerializer.Serialize(new
				{
					v = 1,
					client_id = clientId
				}), cts.Token);
				await ReadIpcMessageAsync(pipe, cts.Token);
				string authorizePayload = JsonSerializer.Serialize(new
				{
					cmd = "AUTHORIZE",
					args = new
					{
						client_id = clientId,
						scopes = new string[3] { "identify", "email", "guilds" }
					},
					nonce = Guid.NewGuid().ToString("N")
				});
				await SendIpcMessageAsync(pipe, 1, authorizePayload, cts.Token);
				while (!cts.Token.IsCancellationRequested)
				{
					(int, string) response = await ReadIpcMessageAsync(pipe, cts.Token);
					PluginLog.Log($"[Discord IPC] Received Opcode {response.Item1}: {response.Item2}");
					using JsonDocument doc = JsonDocument.Parse(response.Item2);
					JsonElement root = doc.RootElement;
					if (root.TryGetProperty("evt", out var evt) && evt.ValueKind == JsonValueKind.String && evt.GetString() == "ERROR")
					{
						string errMsg = "Unknown error";
						int errCode = 0;
						if (root.TryGetProperty("data", out var errData) && errData.ValueKind == JsonValueKind.Object)
						{
							if (errData.TryGetProperty("message", out var errMsgProp) && errMsgProp.ValueKind == JsonValueKind.String)
							{
								errMsg = errMsgProp.GetString() ?? errMsg;
							}
							if (errData.TryGetProperty("code", out var errCodeProp) && errCodeProp.TryGetInt32(out var ec))
							{
								errCode = ec;
							}
						}
						throw new AuthException((errCode != 0) ? $"Discord Auth Error ({errCode}): {errMsg}" : ("Discord Auth Error: " + errMsg));
					}
					if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object && data.TryGetProperty("code", out var codeElement) && codeElement.ValueKind == JsonValueKind.String)
					{
						string? authCode = codeElement.GetString();
						if (!string.IsNullOrEmpty(authCode))
						{
							return authCode;
						}
					}
					if (root.TryGetProperty("code", out var rootCode) && rootCode.ValueKind == JsonValueKind.String)
					{
						string? authCode2 = rootCode.GetString();
						if (!string.IsNullOrEmpty(authCode2))
						{
							return authCode2;
						}
					}
				}
				throw new AuthException("Timed out waiting for Discord authorization.");
			}
			catch (OperationCanceledException)
			{
				throw new AuthException("Timed out waiting for Discord authorization.");
			}
			catch (EndOfStreamException)
			{
				throw new AuthException("Discord closed the authorization pipe. Please ensure Discord is running and try again.");
			}
			catch (IOException ex3)
			{
				throw new AuthException("Discord pipe communication error: " + ex3.Message);
			}
		}
	}

	private static async Task SendIpcMessageAsync(NamedPipeClientStream pipe, int opcode, string payload, CancellationToken ct)
	{
		byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);
		byte[] buffer = new byte[8 + payloadBytes.Length];
		BitConverter.GetBytes(opcode).CopyTo(buffer, 0);
		BitConverter.GetBytes(payloadBytes.Length).CopyTo(buffer, 4);
		payloadBytes.CopyTo(buffer, 8);
		await pipe.WriteAsync(buffer, ct);
		await pipe.FlushAsync(ct);
	}

	private static async Task<(int Opcode, string Payload)> ReadIpcMessageAsync(NamedPipeClientStream pipe, CancellationToken ct)
	{
		byte[] header = new byte[8];
		if (await pipe.ReadAtLeastAsync(header, 8, throwOnEndOfStream: false, ct) < 8)
		{
			throw new EndOfStreamException();
		}
		int opcode = BitConverter.ToInt32(header, 0);
		int length = BitConverter.ToInt32(header, 4);
		byte[] payloadBytes = new byte[length];
		if (await pipe.ReadAtLeastAsync(payloadBytes, length, throwOnEndOfStream: false, ct) < length)
		{
			throw new EndOfStreamException();
		}
		return (Opcode: opcode, Payload: Encoding.UTF8.GetString(payloadBytes));
	}

	private static async Task<string> WaitForCallbackAsync(HttpListener listener, CancellationToken ct)
	{
		using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
		timeout.CancelAfter(TimeSpan.FromMinutes(5.0));
		HttpListenerContext ctx;
		string? code;
		string? error;
		while (true)
		{
			try
			{
				ctx = await listener.GetContextAsync().WaitAsync(timeout.Token);
			}
			catch (OperationCanceledException)
			{
				throw new AuthException(Strings.Auth_Err_Timeout);
			}
			code = HttpUtility.ParseQueryString(ctx.Request.Url?.Query ?? "").Get("code");
			error = HttpUtility.ParseQueryString(ctx.Request.Url?.Query ?? "").Get("error_description");
			if (code != null || error != null)
			{
				break;
			}
			ctx.Response.StatusCode = 404;
			ctx.Response.Close();
		}
		bool ok = code != null;
		byte[] page = Encoding.UTF8.GetBytes(ResultPage(ok, error));
		ctx.Response.ContentType = "text/html; charset=utf-8";
		ctx.Response.ContentLength64 = page.Length;
		await ctx.Response.OutputStream.WriteAsync(page, timeout.Token);
		ctx.Response.Close();
		if (!ok)
		{
			throw new AuthException(error ?? "Sign-in was denied.");
		}
		return code ?? throw new AuthException("Sign-in returned no authorization code.");
	}

	private async Task<AuthSession> ExchangeCodeAsync(string code, string verifier, CancellationToken ct)
	{
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/auth/v1/token?grant_type=pkce")
		{
			Content = new StringContent(JsonSerializer.Serialize(new
			{
				auth_code = code,
				code_verifier = verifier
			}), Encoding.UTF8, "application/json")
		};
		req.Headers.Add("apikey", "");
		HttpResponseMessage res = await _http.SendAsync(req, ct);
		string body = await res.Content.ReadAsStringAsync(ct);
		if (!res.IsSuccessStatusCode)
		{
			throw new AuthException(string.Format(Strings.Auth_Err_TokenExchangeFailed, (int)res.StatusCode, body));
		}
		return JsonSerializer.Deserialize<AuthSession>(body) ?? throw new AuthException(Strings.Auth_Err_TokenExchangeEmpty);
	}

	public async Task<string> GetValidAccessTokenAsync()
	{
		if (string.IsNullOrEmpty(_refreshToken) && string.IsNullOrEmpty(_accessToken))
		{
			throw new AuthException(Strings.Auth_Err_NotSignedIn);
		}
		if (_expiresAt <= DateTimeOffset.UtcNow.AddMinutes(2.0) && !string.IsNullOrEmpty(_refreshToken))
		{
			await _refreshLock.WaitAsync();
			try
			{
				if (_expiresAt <= DateTimeOffset.UtcNow.AddMinutes(2.0))
				{
					await RefreshAsync();
				}
			}
			finally
			{
				_refreshLock.Release();
			}
		}
		return _accessToken ?? throw new AuthException(Strings.Auth_Err_NotSignedIn);
	}

	private async Task RefreshAsync()
	{
		if (string.Equals(Provider, "otp", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		if (IsGoogleSession() && !string.IsNullOrEmpty(_refreshToken))
		{
			HttpRequestMessage googleRefreshReq = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/api/auth/google/refresh")
			{
				Content = new StringContent(JsonSerializer.Serialize(new
				{
					client_id = "719548187884-ps8i4gss2gon2u6bfndjh8uc3iqn0i7k.apps.googleusercontent.com",
					refresh_token = _refreshToken
				}), Encoding.UTF8, "application/json")
			};
			HttpResponseMessage googleRefreshRes = await _http.SendAsync(googleRefreshReq);
			if (!googleRefreshRes.IsSuccessStatusCode)
			{
				int code = (int)googleRefreshRes.StatusCode;
				if (code >= 500 || code == 429)
				{
					throw new HttpRequestException($"Transient Google refresh error: HTTP {code}");
				}
				throw new AuthException($"Google token refresh failed ({code}).");
			}
			using JsonDocument doc = JsonDocument.Parse(await googleRefreshRes.Content.ReadAsStringAsync());
			JsonElement root = doc.RootElement;
			if (!root.TryGetProperty("access_token", out var atProp) || string.IsNullOrEmpty(atProp.GetString()))
			{
				throw new AuthException("Google token refresh returned no access token.");
			}
			_accessToken = atProp.GetString();
			JsonElement expProp;
			int e;
			int exp = ((root.TryGetProperty("expires_in", out expProp) && expProp.TryGetInt32(out e)) ? e : 3600);
			_expiresAt = DateTimeOffset.UtcNow.AddSeconds(exp);
			if (root.TryGetProperty("refresh_token", out var rtProp) && !string.IsNullOrEmpty(rtProp.GetString()))
			{
				_refreshToken = rtProp.GetString();
			}
			Provider = "google";
			SaveStored(new StoredAuth
			{
				RefreshToken = _refreshToken ?? "",
				AccessToken = _accessToken ?? "",
				ExpiresAt = _expiresAt,
				Username = Username,
				UserId = UserId,
				AvatarUrl = AvatarUrl,
				DiscordId = null,
				Provider = "google"
			});
			return;
		}
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://auth.netrungames.workers.dev/auth/v1/token?grant_type=refresh_token")
		{
			Content = new StringContent(JsonSerializer.Serialize(new
			{
				refresh_token = _refreshToken
			}), Encoding.UTF8, "application/json")
		};
		req.Headers.Add("apikey", "");
		HttpResponseMessage res = await _http.SendAsync(req);
		string json = await res.Content.ReadAsStringAsync();
		if (!res.IsSuccessStatusCode)
		{
			int code2 = (int)res.StatusCode;
			if (code2 >= 500 || code2 == 429)
			{
				throw new HttpRequestException($"Transient Discord refresh error: HTTP {code2}");
			}
			throw new AuthException(string.Format(Strings.Auth_Err_RefreshFailed, code2));
		}
		AuthSession session = JsonSerializer.Deserialize<AuthSession>(json) ?? throw new AuthException(Strings.Auth_Err_RefreshEmpty);
		ApplySession(session);
	}

	public void SignOut()
	{
		ClearSession();
		try
		{
			using RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\DataJackUI");
			key?.SetValue("OnboardingComplete", 0, RegistryValueKind.DWord);
		}
		catch
		{
		}
		NotifyAuthStateChanged();
	}

	public void NotifyAuthStateChanged()
	{
		if (this.AuthStateChanged == null)
		{
			return;
		}
		Delegate[] invocationList = this.AuthStateChanged.GetInvocationList();
		foreach (Delegate handler in invocationList)
		{
			try
			{
				Dispatcher? dispatcher = Application.Current?.Dispatcher;
				if (dispatcher != null && !dispatcher.CheckAccess())
				{
					dispatcher.Invoke(() => handler.DynamicInvoke());
				}
				else
				{
					handler.DynamicInvoke();
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private void ApplySession(AuthSession session)
	{
		_accessToken = session.AccessToken;
		_refreshToken = session.RefreshToken;
		_expiresAt = DateTimeOffset.UtcNow.AddSeconds(session.ExpiresIn);
		if (session.User != null)
		{
			UserMetadata? meta = session.User.Metadata;
			DisplayName = meta?.CustomClaims?.GlobalName ?? meta?.FullName ?? meta?.Name ?? session.User.Email;
			object? obj = meta?.UserName;
			if (obj == null)
			{
				obj = meta?.CustomClaims?.PreferredUsername;
				if (obj == null)
				{
					obj = meta?.Name;
					if (obj == null)
					{
						string? email = session.User.Email;
						obj = ((email != null && email.Contains('@')) ? email.Split('@')[0] : email);
					}
				}
			}
			Username = (string?)obj;
			UserId = session.User.Id ?? DiscordId ?? "";
			Email = session.User.Email;
			AvatarUrl = meta?.AvatarUrl;
			DiscordId = meta?.ProviderId ?? meta?.Sub ?? ((!string.IsNullOrEmpty(session.User.Id)) ? session.User.Id : DiscordId);
		}
		Provider = "discord";
		SaveStored(new StoredAuth
		{
			RefreshToken = _refreshToken,
			AccessToken = _accessToken,
			ExpiresAt = _expiresAt,
			Username = Username,
			UserId = UserId,
			AvatarUrl = AvatarUrl,
			DiscordId = DiscordId,
			Provider = "discord"
		});
	}

	private void ClearSession()
	{
		_accessToken = null;
		_refreshToken = null;
		_expiresAt = default(DateTimeOffset);
		string? text = (Provider = null);
		string? text3 = (DiscordId = text);
		string? text5 = (AvatarUrl = text3);
		string? text7 = (Email = text5);
		string? text9 = (UserId = text7);
		string? displayName = (Username = text9);
		DisplayName = displayName;
		try
		{
			File.Delete(AuthFile);
		}
		catch
		{
		}
	}

	public static string GetMachineId()
	{
		try
		{
			using RegistryKey? key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography");
			string? guid = key?.GetValue("MachineGuid")?.ToString();
			if (!string.IsNullOrWhiteSpace(guid))
			{
				return guid;
			}
		}
		catch
		{
		}
		return Environment.MachineName;
	}

	private static byte[] GetMachineKey()
	{
		StringBuilder sb = new StringBuilder();
		sb.Append(Environment.MachineName).Append('|');
		sb.Append(Environment.UserName).Append('|');
		sb.Append(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)).Append('|');
		try
		{
			using RegistryKey? key = Registry.LocalMachine.OpenSubKey("SOFTWARE\\Microsoft\\Cryptography");
			sb.Append(key?.GetValue("MachineGuid")?.ToString()).Append('|');
		}
		catch
		{
		}
		try
		{
			sb.Append(WindowsIdentity.GetCurrent().User?.Value).Append('|');
		}
		catch
		{
		}
		byte[] ikm = Encoding.UTF8.GetBytes(sb.ToString());
		return HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 32, AppSalt, "DataJackUI.MachineKey"u8.ToArray());
	}

	private static byte[] GetDpapiEntropy()
	{
		byte[] key = GetMachineKey();
		try
		{
			return HKDF.DeriveKey(HashAlgorithmName.SHA256, key, 32, AppSalt, DpapiInfo);
		}
		finally
		{
			CryptographicOperations.ZeroMemory(key);
		}
	}

	internal static StoredAuth? LoadStored()
	{
		try
		{
			if (!File.Exists(AuthFile))
			{
				return null;
			}
			byte[] fileBytes = File.ReadAllBytes(AuthFile);
			if (fileBytes.Length == 0)
			{
				return null;
			}
			byte[]? payload = null;
			byte[] entropy = GetDpapiEntropy();
			bool isLegacy = false;
			try
			{
				payload = ProtectedData.Unprotect(fileBytes, entropy, DataProtectionScope.CurrentUser);
			}
			catch
			{
				try
				{
					payload = ProtectedData.Unprotect(fileBytes, null, DataProtectionScope.CurrentUser);
					isLegacy = true;
				}
				catch
				{
					return null;
				}
			}
			finally
			{
				CryptographicOperations.ZeroMemory(entropy);
			}
			if (payload == null || payload.Length == 0)
			{
				return null;
			}
			if (isLegacy || payload[0] != 1)
			{
				StoredAuth? legacyAuth = JsonSerializer.Deserialize<StoredAuth>(payload);
				if (legacyAuth != null)
				{
					SaveStored(legacyAuth);
				}
				return legacyAuth;
			}
			if (payload.Length < 29)
			{
				return null;
			}
			byte[] nonce = payload[1..13];
			byte[] tag = payload[13..29];
			byte[] cipherBytes = payload[29..];
			byte[] plainBytes = new byte[cipherBytes.Length];
			byte[] key = GetMachineKey();
			try
			{
				using (AesGcm aesGcm = new AesGcm(key, 16))
				{
					aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);
				}
				return JsonSerializer.Deserialize<StoredAuth>(plainBytes);
			}
			finally
			{
				CryptographicOperations.ZeroMemory(plainBytes);
				CryptographicOperations.ZeroMemory(key);
			}
		}
		catch
		{
			return null;
		}
	}

	internal static void SaveStored(StoredAuth auth)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(AuthFile)!);
		byte[] plainBytes = JsonSerializer.SerializeToUtf8Bytes(auth);
		byte[] key = GetMachineKey();
		byte[] entropy = GetDpapiEntropy();
		try
		{
			byte[] nonce = RandomNumberGenerator.GetBytes(12);
			byte[] tag = new byte[16];
			byte[] cipherBytes = new byte[plainBytes.Length];
			using (AesGcm aesGcm = new AesGcm(key, 16))
			{
				aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);
			}
			byte[] payload = new byte[29 + cipherBytes.Length];
			payload[0] = 1;
			Buffer.BlockCopy(nonce, 0, payload, 1, 12);
			Buffer.BlockCopy(tag, 0, payload, 13, 16);
			Buffer.BlockCopy(cipherBytes, 0, payload, 29, cipherBytes.Length);
			byte[] enc = ProtectedData.Protect(payload, entropy, DataProtectionScope.CurrentUser);
			int attempt = 0;
			while (true)
			{
				try
				{
					File.WriteAllBytes(AuthFile, enc);
					break;
				}
				catch (IOException) when (attempt < 3)
				{
					Thread.Sleep(150);
				}
				catch
				{
					break;
				}
				attempt++;
			}
		}
		finally
		{
			CryptographicOperations.ZeroMemory(plainBytes);
			CryptographicOperations.ZeroMemory(key);
			CryptographicOperations.ZeroMemory(entropy);
		}
	}

	private static string CreateCodeVerifier()
	{
		return Base64Url(RandomNumberGenerator.GetBytes(48));
	}

	private static string CreateCodeChallenge(string verifier)
	{
		return Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
	}

	private static int GetRandomPort()
	{
		TcpListener tcpListener = new TcpListener(IPAddress.Loopback, 0);
		tcpListener.Start();
		int port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
		tcpListener.Stop();
		return port;
	}

	private static string Base64Url(byte[] bytes)
	{
		return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	private static string ResultPage(bool ok, string? error)
	{
		return $"<!doctype html>\r\n<html><head><meta charset=\"utf-8\"><title>DataJackUI</title>\r\n<style>\r\n  body {{ background:#0b0b12; color:#e5e7eb; font-family:'Segoe UI',sans-serif;\r\n         display:flex; align-items:center; justify-content:center; height:100vh; margin:0; }}\r\n  .card {{ text-align:center; padding:2.5rem 3rem; background:#14141c;\r\n          border:1px solid rgba(255,255,255,.08); border-radius:14px; }}\r\n  h1 {{ font-size:1.3rem; margin:0 0 .5rem; color:{(ok ? "#a78bfa" : "#f87171")}; }}\r\n  p {{ color:#9ca3af; font-size:.95rem; margin:0; }}\r\n</style></head>\r\n<body><div class=\"card\">\r\n  <h1>{(ok ? "Signed in!" : "Sign-in failed")}</h1>\r\n  <p>{(ok ? "You can close this tab and return to DataJackUI." : WebUtility.HtmlEncode(error ?? "Please try again from the app."))}</p>\r\n</div>\r\n<script>try {{ history.replaceState(null, '', window.location.pathname); }} catch {{}}</script>\r\n</body></html>";
	}
}
