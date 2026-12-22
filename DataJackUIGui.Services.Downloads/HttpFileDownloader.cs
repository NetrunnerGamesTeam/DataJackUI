using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services.Downloads;

internal static class HttpFileDownloader
{
	public static readonly string StagingFolder = Path.Combine(Path.GetTempPath(), "DataJackUIGui", "downloads");

	public static async Task<DownloadedFile> SaveResponseAsync(HttpResponseMessage res, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		string fileName = res.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? fallbackName;
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char c in invalidFileNameChars)
		{
			fileName = fileName.Replace(c, '_');
		}
		Directory.CreateDirectory(StagingFolder);
		string filePath = Path.Combine(StagingFolder, fileName);
		long? total = res.Content.Headers.ContentLength;
		DownloadedFile result;
		await using (Stream src = await res.Content.ReadAsStreamAsync(ct))
		{
			DownloadedFile downloadedFile;
			await using (FileStream dst = File.Create(filePath))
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
					progress?.Report(new DownloadProgress(written, total));
				}
				progress?.Report(new DownloadProgress(written, total ?? written));
				downloadedFile = new DownloadedFile(filePath, fileName);
			}
			result = downloadedFile;
		}
		return result;
	}

	public static void SweepStale()
	{
		try
		{
			if (!Directory.Exists(StagingFolder))
			{
				return;
			}
			DateTime cutoff = DateTime.UtcNow.AddDays(-1.0);
			foreach (string path in Directory.EnumerateFiles(StagingFolder))
			{
				try
				{
					if (File.GetLastWriteTimeUtc(path) < cutoff)
					{
						MachineProtectionService.SecureDelete(path);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}
}
