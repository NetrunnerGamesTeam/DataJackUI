using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class GithubProxy
{
	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromMinutes(5.0)
	};

	private static bool? _preferDirectGithub;

	private static readonly SemaphoreSlim _probeLock = new SemaphoreSlim(1, 1);

	private async Task EnsureRouteSelectedAsync(CancellationToken ct)
	{
		if (_preferDirectGithub.HasValue)
		{
			return;
		}
		await _probeLock.WaitAsync(ct);
		HttpClient probeHttp;
		try
		{
			if (_preferDirectGithub.HasValue)
			{
				return;
			}
			probeHttp = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(3.0)
			};
			try
			{
				string cfUrl = ((AppConfig.GithubDownloadMirrors.Length != 0) ? (AppConfig.GithubDownloadMirrors[0] + "https://github.com/NetrunnerGamesTeam/DataJackUI/releases/latest/download/releases.win.json") : "https://github.com/NetrunnerGamesTeam/DataJackUI/releases/latest/download/releases.win.json");
				Task<long> directTask = MeasureMsAsync("https://github.com/NetrunnerGamesTeam/DataJackUI/releases/latest/download/releases.win.json");
				Task<long> cfTask = MeasureMsAsync(cfUrl);
				await Task.WhenAll<long>(directTask, cfTask);
				_preferDirectGithub = directTask.Result < cfTask.Result;
			}
			finally
			{
				if (probeHttp != null)
				{
					((IDisposable)probeHttp).Dispose();
				}
			}
		}
		catch
		{
			_ = _preferDirectGithub == true;
			if (!_preferDirectGithub.HasValue)
			{
				bool value = false;
				_preferDirectGithub = value;
			}
		}
		finally
		{
			_probeLock.Release();
		}
		async Task<long> MeasureMsAsync(string probeUrl)
		{
			_ = 1;
			try
			{
				Stopwatch sw = Stopwatch.StartNew();
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, probeUrl);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUIGui");
				using HttpResponseMessage res = await probeHttp.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
				if (!res.IsSuccessStatusCode)
				{
					return long.MaxValue;
				}
				await res.Content.ReadAsByteArrayAsync(ct);
				sw.Stop();
				return sw.ElapsedMilliseconds;
			}
			catch
			{
				return long.MaxValue;
			}
		}
	}

	private static bool IsGithub(string url)
	{
		if (!url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://api.github.com/", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://raw.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
		{
			return url.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static IEnumerable<string> Candidates(string url)
	{
		if (!IsGithub(url))
		{
			yield return url;
			yield break;
		}
		string[] mirrors = (url.StartsWith("https://api.github.com/", StringComparison.OrdinalIgnoreCase) ? AppConfig.GithubApiMirrors : AppConfig.GithubDownloadMirrors);
		if (_preferDirectGithub == true)
		{
			yield return url;
			string[] array = mirrors;
			foreach (string mirror in array)
			{
				yield return mirror + url;
			}
		}
		else
		{
			string[] array = mirrors;
			foreach (string mirror2 in array)
			{
				yield return mirror2 + url;
			}
			yield return url;
		}
	}

	public async Task<HttpResponseMessage?> SendAsync(string url, CancellationToken ct = default(CancellationToken))
	{
		if (IsGithub(url))
		{
			await EnsureRouteSelectedAsync(ct);
		}
		HttpResponseMessage? lastResponse = null;
		foreach (string candidate in Candidates(url))
		{
			try
			{
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, candidate);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUIGui");
				req.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
				HttpResponseMessage res = await _http.SendAsync(req, ct);
				if (res.IsSuccessStatusCode)
				{
					return res;
				}
				lastResponse?.Dispose();
				lastResponse = res;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch
			{
			}
		}
		return lastResponse;
	}

	public async Task DownloadAsync(string url, string destPath, IProgress<double?>? progress, CancellationToken ct = default(CancellationToken))
	{
		if (IsGithub(url))
		{
			await EnsureRouteSelectedAsync(ct);
		}
		Exception? last = null;
		foreach (string candidate in Candidates(url))
		{
			try
			{
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, candidate);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUIGui");
				using HttpResponseMessage res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
				res.EnsureSuccessStatusCode();
				long? total = res.Content.Headers.ContentLength;
				await using Stream src = await res.Content.ReadAsStreamAsync(ct);
				await using (FileStream dst = File.Create(destPath))
				{
					byte[] buffer = new byte[81920];
					long written = 0L;
					while (true)
					{
						int num;
						int read = (num = await src.ReadAsync(buffer, ct));
						if (num <= 0)
						{
							break;
						}
						await dst.WriteAsync(buffer.AsMemory(0, read), ct);
						written += read;
						progress?.Report((total.HasValue && total.GetValueOrDefault() > 0) ? new double?((double)written / (double)total.Value) : ((double?)null));
					}
				}
				return;
			}
			catch (OperationCanceledException) when (ct.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex2)
			{
				last = ex2;
				try
				{
					File.Delete(destPath);
				}
				catch
				{
				}
			}
		}
		throw last ?? new HttpRequestException("Could not download " + url + " from GitHub or any mirror.");
	}
}
