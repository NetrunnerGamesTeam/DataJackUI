using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class DenuvoFix
{
	private bool _hasManifest;

	private bool _hasFix = true;

	private string? _manifestFilename;

	private string? _fixFilename;

	[JsonPropertyName("id")]
	public string Id { get; set; } = "";

	[JsonPropertyName("title")]
	public string Title { get; set; } = "";

	[JsonPropertyName("description")]
	public string? Description { get; set; }

	[JsonPropertyName("tags")]
	public List<DenuvoTag> Tags { get; set; } = new List<DenuvoTag>();

	[JsonPropertyName("hasManifest")]
	public bool HasManifest
	{
		get
		{
			return _hasManifest;
		}
		set
		{
			_hasManifest = value;
		}
	}

	[JsonPropertyName("has_manifest")]
	public bool HasManifestSnake
	{
		set
		{
			_hasManifest = value;
		}
	}

	[JsonPropertyName("hasFix")]
	public bool HasFix
	{
		get
		{
			return _hasFix;
		}
		set
		{
			_hasFix = value;
		}
	}

	[JsonPropertyName("has_fix")]
	public bool HasFixSnake
	{
		set
		{
			_hasFix = value;
		}
	}

	[JsonPropertyName("manifestFilename")]
	public string? ManifestFilename
	{
		get
		{
			return _manifestFilename;
		}
		set
		{
			_manifestFilename = value;
		}
	}

	[JsonPropertyName("manifest_filename")]
	public string? ManifestFilenameSnake
	{
		set
		{
			_manifestFilename = value;
		}
	}

	[JsonPropertyName("fixFilename")]
	public string? FixFilename
	{
		get
		{
			return _fixFilename;
		}
		set
		{
			_fixFilename = value;
		}
	}

	[JsonPropertyName("fix_filename")]
	public string? FixFilenameSnake
	{
		set
		{
			_fixFilename = value;
		}
	}

	[JsonPropertyName("file_size")]
	public long? FileSize { get; set; }

	[JsonPropertyName("fileSize")]
	public long? FileSizeCamel
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("size_bytes")]
	public long? SizeBytes
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("bytes")]
	public long? Bytes
	{
		set
		{
			FileSize = value;
		}
	}

	[JsonPropertyName("size")]
	public JsonElement? SizeRaw
	{
		set
		{
			if (!value.HasValue)
			{
				return;
			}
			JsonElement elem = value.GetValueOrDefault();
			if (elem.ValueKind == JsonValueKind.Number && elem.TryGetInt64(out var l))
			{
				FileSize = l;
			}
			else if (elem.ValueKind == JsonValueKind.String)
			{
				string s = elem.GetString() ?? "";
				if (long.TryParse(s, out var parsedL))
				{
					FileSize = parsedL;
				}
				else if (!string.IsNullOrWhiteSpace(s))
				{
					SizeStr = s;
				}
			}
		}
	}

	[JsonPropertyName("size_str")]
	public string? SizeStr { get; set; }

	[JsonPropertyName("sizeStr")]
	public string? SizeStrCamel
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("size_formatted")]
	public string? SizeFormatted
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("formatted_size")]
	public string? FormattedSize
	{
		set
		{
			SizeStr = value;
		}
	}

	[JsonPropertyName("download_url")]
	public string? DownloadUrl { get; set; }

	[JsonPropertyName("downloadUrl")]
	public string? DownloadUrlCamel
	{
		set
		{
			DownloadUrl = value;
		}
	}

	[JsonPropertyName("notes")]
	public string? Notes { get; set; }

	[JsonPropertyName("notes_en")]
	public string? NotesEn
	{
		set
		{
			Notes = value;
		}
	}

	[JsonPropertyName("createdAt")]
	public string? CreatedAt { get; set; }

	[JsonPropertyName("created_at")]
	public string? CreatedAtSnake
	{
		set
		{
			CreatedAt = value;
		}
	}
}
