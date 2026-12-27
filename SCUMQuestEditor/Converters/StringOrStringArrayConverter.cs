#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SCUMQuestEditor.Converters
{
    /// <summary>
    /// Reads either a single JSON string or an array of strings, and always writes an array.
    /// Used for the CatchFish "CircularAreaName" key, whose exact shape (string vs array)
    /// has not been verified against the game parser.
    /// </summary>
    public class StringOrStringArrayConverter : JsonConverter<List<string>>
    {
        public override List<string>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var result = new List<string>();

            if (reader.TokenType == JsonTokenType.String)
            {
                var single = reader.GetString();
                if (!string.IsNullOrEmpty(single))
                {
                    result.Add(single);
                }
                return result;
            }

            if (reader.TokenType == JsonTokenType.StartArray)
            {
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType == JsonTokenType.String)
                    {
                        var item = reader.GetString();
                        if (!string.IsNullOrEmpty(item))
                        {
                            result.Add(item);
                        }
                    }
                    else
                    {
                        throw new JsonException("CircularAreaName array elements must be strings.");
                    }
                }
                return result;
            }

            throw new JsonException("CircularAreaName must be a string or an array of strings.");
        }

        public override void Write(Utf8JsonWriter writer, List<string> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (var item in value)
            {
                writer.WriteStringValue(item);
            }
            writer.WriteEndArray();
        }
    }
}
