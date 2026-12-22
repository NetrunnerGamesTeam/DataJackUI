using System;
using System.IO;
using System.Security.Cryptography;

namespace DataJackUIGui.Services;

internal static class AssetHash
{
	public static string OfFile(string path)
	{
		using FileStream s = File.OpenRead(path);
		return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();
	}

	public static string? ParseDigest(string? digest)
	{
		if (string.IsNullOrWhiteSpace(digest))
		{
			return null;
		}
		int colon = digest.IndexOf(':');
		string text;
		if (colon < 0)
		{
			text = digest;
		}
		else
		{
			int num = colon + 1;
			text = digest.Substring(num, digest.Length - num);
		}
		return text.Trim().ToLowerInvariant();
	}

	public static bool Matches(string path, string? assetDigest)
	{
		string? want = ParseDigest(assetDigest);
		if (want == null)
		{
			return true;
		}
		return OfFile(path).Equals(want, StringComparison.OrdinalIgnoreCase);
	}
}
