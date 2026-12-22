using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Models;

public class AllowedAppIdsConverter : JsonConverter<List<long>>
{
	public override List<long> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		List<long> list = new List<long>();
		if (reader.TokenType != JsonTokenType.StartArray)
		{
			return list;
		}
		while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
		{
			long parsedNum;
			if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var num))
			{
				list.Add(num);
			}
			else if (reader.TokenType == JsonTokenType.String && long.TryParse(reader.GetString(), out parsedNum))
			{
				list.Add(parsedNum);
			}
		}
		return list;
	}

	public override void Write(Utf8JsonWriter writer, List<long> value, JsonSerializerOptions options)
	{
		writer.WriteStartArray();
		foreach (long id in value)
		{
			writer.WriteNumberValue(id);
		}
		writer.WriteEndArray();
	}
}
