using System;
using System.IO;
using System.Security.Cryptography;

namespace DataJackUIGui.Services;

public static class FileHash
{
	public static string? Sha256(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}
		try
		{
			using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 65536, FileOptions.SequentialScan);
			return Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
		}
		catch
		{
			return null;
		}
	}

	public static bool Matches(string? path, string? expected)
	{
		if (string.IsNullOrEmpty(expected))
		{
			return true;
		}
		return string.Equals(Sha256(path), expected, StringComparison.OrdinalIgnoreCase);
	}
}
