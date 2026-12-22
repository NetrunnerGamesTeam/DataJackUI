using System;
using System.Collections.Generic;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class IceBreakerIpcClient
{
	private const string PipeName = "IceBreaker_IPC";

	private async Task<string?> SendCommandAsync(string command, int timeoutMs = 1000)
	{
		_ = 3;
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
			using NamedPipeClientStream pipe = new NamedPipeClientStream(".", "IceBreaker_IPC", PipeDirection.InOut, PipeOptions.Asynchronous);
			await pipe.ConnectAsync(cts.Token);
			byte[] requestBytes = Encoding.UTF8.GetBytes(command.Trim() + "\n");
			await pipe.WriteAsync(requestBytes, cts.Token);
			await pipe.FlushAsync(cts.Token);
			byte[] buffer = new byte[4096];
			int bytesRead = await pipe.ReadAsync(buffer, cts.Token);
			if (bytesRead <= 0)
			{
				return null;
			}
			return Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
		}
		catch
		{
			return null;
		}
	}

	public async Task<bool> IsAvailableAsync()
	{
		return await SendCommandAsync("PING", 500) == "PONG";
	}

	public async Task<string?> GetVersionAsync()
	{
		return await SendCommandAsync("VERSION", 800);
	}

	public async Task<List<uint>> GetUnlockedAppsAsync()
	{
		string? res = await SendCommandAsync("GET_UNLOCKED", 1500);
		List<uint> list = new List<uint>();
		if (string.IsNullOrWhiteSpace(res))
		{
			return list;
		}
		string[] array = res.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (uint.TryParse(array[i], out var id))
			{
				list.Add(id);
			}
		}
		return list;
	}

	public async Task<bool> UnlockAppAsync(uint appId)
	{
		return (await SendCommandAsync($"UNLOCK {appId}"))?.StartsWith("OK") ?? false;
	}

	public async Task<bool> LockAppAsync(uint appId)
	{
		return (await SendCommandAsync($"LOCK {appId}"))?.StartsWith("OK") ?? false;
	}

	public async Task<bool> ReloadManifestsAsync()
	{
		return (await SendCommandAsync("RELOAD", 1500))?.StartsWith("OK") ?? false;
	}

	public async Task<bool> RetryAppDownloadAsync(uint appId)
	{
		return (await SendCommandAsync($"RETRY_APP {appId}", 1500))?.StartsWith("OK") ?? false;
	}
}
