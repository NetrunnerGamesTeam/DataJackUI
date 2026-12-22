using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class DenuvoGameListing
{
	private int _fixCount;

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

	[JsonPropertyName("fix_id")]
	public string? FixId { get; set; }

	[JsonPropertyName("fixId")]
	public string? FixIdCamel
	{
		set
		{
			FixId = value;
		}
	}

	[JsonPropertyName("appid")]
	public string AppId { get; set; } = "";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "";

	[JsonPropertyName("header_image")]
	public string? HeaderImage { get; set; }

	[JsonPropertyName("online_url")]
	public string? OnlineUrl { get; set; }

	[JsonPropertyName("fixCount")]
	public int FixCount
	{
		get
		{
			if (_fixCount <= 0)
			{
				return 1;
			}
			return _fixCount;
		}
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("fix_count")]
	public int FixCountAlt1
	{
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("fixes_count")]
	public int FixCountAlt2
	{
		set
		{
			_fixCount = value;
		}
	}

	[JsonPropertyName("tags")]
	public List<DenuvoTag> Tags { get; set; } = new List<DenuvoTag>();
}
