using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace DataJackUIGui.Services;

public class PaymentService
{
	private readonly HttpClient _http;

	private readonly SettingsService _settings;

	private readonly AuthService _auth;

	private static BitmapImage? _qr100;

	private static BitmapImage? _qr200;

	public PaymentService(SettingsService settings, AuthService auth)
	{
		_http = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(15.0)
		};
		_http.DefaultRequestHeaders.Add("User-Agent", "DataJackUI/2.0");
		_settings = settings;
		_auth = auth;
	}

	public static BitmapImage GetQr100Image()
	{
		if (_qr100 == null)
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.UriSource = new Uri("pack://application:,,,/Resources/QR/qr_100.png", UriKind.Absolute);
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_qr100 = bitmapImage;
		}
		return _qr100;
	}

	public static BitmapImage GetQr200Image()
	{
		if (_qr200 == null)
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.UriSource = new Uri("pack://application:,,,/Resources/QR/qr_200.png", UriKind.Absolute);
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			_qr200 = bitmapImage;
		}
		return _qr200;
	}

	public async Task<bool> IsAppUnlockedAsync(long appId)
	{
		if (_auth.IsOwner)
		{
			return true;
		}
		if (_auth.IsAppAllowed(appId))
		{
			return true;
		}
		if (_settings.IsAppUnlocked(appId))
		{
			return true;
		}
		string? discordId = ((!string.IsNullOrEmpty(_auth.DiscordId)) ? _auth.DiscordId : _auth.UserId);
		if (!string.IsNullOrEmpty(discordId))
		{
			try
			{
				string url = $"{"https://payments.netrunnergames.workers.dev"}/api/payment/check?discord_id={Uri.EscapeDataString(discordId)}&appid={appId}";
				HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
				if (_auth.IsSignedIn)
				{
					try
					{
						string token = await _auth.GetValidAccessTokenAsync();
						req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
					}
					catch
					{
					}
				}
				HttpResponseMessage res = await _http.SendAsync(req);
				if (res.IsSuccessStatusCode)
				{
					using JsonDocument doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
					if (doc.RootElement.TryGetProperty("unlocked", out var unProp) && unProp.GetBoolean())
					{
						_settings.UnlockApp(appId);
						return true;
					}
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public async Task<(bool Success, string? Error)> VerifyPaymentAsync(long appId, string utr, int amount, bool isDenuvo, string referralCode = "")
	{
		string cleanUtr = utr.Trim();
		if (cleanUtr.Length != 12 || !long.TryParse(cleanUtr, out var _))
		{
			return (Success: false, Error: "Please enter a valid 12-digit UPI Reference / UTR number.");
		}
		string cleanReferral = referralCode?.Trim() ?? "";
		if (string.IsNullOrWhiteSpace(cleanReferral))
		{
			return (Success: false, Error: "Please select your Provider.");
		}
		string? discordId = ((!string.IsNullOrEmpty(_auth.DiscordId)) ? _auth.DiscordId : _auth.UserId);
		string? token = null;
		if (_auth.IsSignedIn)
		{
			try
			{
				token = await _auth.GetValidAccessTokenAsync();
			}
			catch (Exception ex)
			{
				return (Success: false, Error: "Authentication error: " + ex.Message + ". Please sign in again.");
			}
		}
		if (string.IsNullOrEmpty(token))
		{
			return (Success: false, Error: "Unauthorized. Valid login required to verify payments. Please sign in to Discord first.");
		}
		try
		{
			var payload = new
			{
				discord_id = discordId,
				appid = appId,
				utr = cleanUtr,
				amount = amount,
				is_denuvo = isDenuvo,
				referral_code = cleanReferral,
				token = token,
				access_token = token
			};
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://payments.netrunnergames.workers.dev/api/payment/verify")
			{
				Content = JsonContent.Create(payload)
			};
			req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			HttpResponseMessage res = await _http.SendAsync(req);
			if (!res.IsSuccessStatusCode)
			{
				string errStr = await res.Content.ReadAsStringAsync();
				try
				{
					using JsonDocument doc = JsonDocument.Parse(errStr);
					if (doc.RootElement.TryGetProperty("error", out var eProp))
					{
						return (Success: false, Error: eProp.GetString() ?? "Payment verification failed.");
					}
				}
				catch
				{
				}
				return (Success: false, Error: "Payment verification failed. Check your UTR number and try again.");
			}
			_settings.UnlockApp(appId);
			try
			{
				await _auth.RefreshEntitlementsAsync();
			}
			catch
			{
			}
			return (Success: true, Error: null);
		}
		catch (Exception ex2)
		{
			return (Success: false, Error: "Network error: " + ex2.Message);
		}
	}

	public async Task<IReadOnlyList<ResellerOption>> GetResellersAsync()
	{
		_ = 2;
		try
		{
			HttpResponseMessage res = await _http.GetAsync("https://resellers.netrunnergames.workers.dev/api/resellers");
			if (res.IsSuccessStatusCode)
			{
				using JsonDocument doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
				if (doc.RootElement.TryGetProperty("resellers", out var arr) && arr.ValueKind == JsonValueKind.Array)
				{
					List<ResellerOption> list = new List<ResellerOption>();
					foreach (JsonElement item2 in arr.EnumerateArray())
					{
						JsonElement cn;
						string? company = (item2.TryGetProperty("company_name", out cn) ? cn.GetString() : null);
						if (!string.IsNullOrWhiteSpace(company))
						{
							list.Add(new ResellerOption(company));
						}
					}
					return list;
				}
			}
		}
		catch
		{
		}
		return Array.Empty<ResellerOption>();
	}
}
