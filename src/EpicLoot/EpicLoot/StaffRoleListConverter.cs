using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace EpicLoot;

public class StaffRoleListConverter : JsonConverter
{
	public override bool CanWrite => false;

	public override bool CanConvert(Type objectType)
	{
		return objectType == typeof(List<StaffRole>);
	}

	public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
	{
		List<StaffRole> list = new List<StaffRole>();
		if (reader.TokenType == JsonToken.Null)
		{
			return list;
		}
		if (reader.TokenType != JsonToken.StartArray)
		{
			throw new JsonSerializationException($"AllowedStaffRoles must be a list, not {reader.TokenType}.");
		}
		while (reader.Read() && reader.TokenType != JsonToken.EndArray)
		{
			object value = reader.Value;
			if (reader.TokenType switch
			{
				JsonToken.Integer => Enum.IsDefined(typeof(StaffRole), Convert.ToInt32(value)),
				JsonToken.String => Enum.TryParse<StaffRole>((string)value, ignoreCase: true, out var result) && Enum.IsDefined(typeof(StaffRole), result),
				_ => false,
			})
			{
				list.Add((reader.TokenType == JsonToken.Integer) ? ((StaffRole)Convert.ToInt32(value)) : ((StaffRole)Enum.Parse(typeof(StaffRole), (string)value, ignoreCase: true)));
				continue;
			}
			EpicLoot.LogWarningForce($"Unknown staff role '{value ?? ((object)reader.TokenType)}' in AllowedStaffRoles was " + "ignored. Roles are " + string.Join(", ", Enum.GetNames(typeof(StaffRole))) + ".");
			reader.Skip();
		}
		return list;
	}

	public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
	{
		throw new NotSupportedException();
	}
}
