using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DataJackUIGui.Services;

public static class MachineProtectionService
{
	private static readonly byte[] Entropy = "NetrunnerGames:IceBreaker:v1"u8.ToArray();

	public const string HeaderPrefix = "-- [NETRUNNER_MACHINE_LOCKED_V1]";

	public static byte[] Protect(byte[] data)
	{
		try
		{
			return ProtectedData.Protect(data, Entropy, DataProtectionScope.LocalMachine);
		}
		catch
		{
			return data;
		}
	}

	public static byte[] Unprotect(byte[] encryptedData)
	{
		try
		{
			return ProtectedData.Unprotect(encryptedData, Entropy, DataProtectionScope.LocalMachine);
		}
		catch
		{
			return encryptedData;
		}
	}

	public static string ProtectLua(long appId, string plainLua)
	{
		string base64 = Convert.ToBase64String(Protect(Encoding.UTF8.GetBytes(plainLua)));
		return $"{"-- [NETRUNNER_MACHINE_LOCKED_V1]"}\n-- AppId: {appId}\n-- Scope: LocalMachine-DPAPI\n-- HardwareSignature: {base64}\n\n" + plainLua;
	}

	public static void LockInstalledFile(string filePath, long appId)
	{
		try
		{
			if (!File.Exists(filePath))
			{
				return;
			}
			if (filePath.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
			{
				string content = File.ReadAllText(filePath);
				if (!content.StartsWith("-- [NETRUNNER_MACHINE_LOCKED_V1]", StringComparison.Ordinal))
				{
					string locked = ProtectLua(appId, content);
					File.WriteAllText(filePath, locked);
				}
			}
			File.SetAttributes(filePath, FileAttributes.Normal);
		}
		catch
		{
		}
	}

	public static void SecureDelete(string filePath)
	{
		try
		{
			if (!File.Exists(filePath))
			{
				return;
			}
			try
			{
				long len = new FileInfo(filePath).Length;
				if (len > 0 && len < 104857600)
				{
					using FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Write, FileShare.None);
					byte[] zeroes = new byte[Math.Min(len, 65536L)];
					long remaining = len;
					while (remaining > 0)
					{
						int toWrite = (int)Math.Min(remaining, zeroes.Length);
						stream.Write(zeroes, 0, toWrite);
						remaining -= toWrite;
					}
					stream.Flush();
				}
			}
			catch
			{
			}
			File.Delete(filePath);
		}
		catch
		{
		}
	}
}
