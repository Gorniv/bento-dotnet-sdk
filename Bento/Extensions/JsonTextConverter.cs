using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bento.Extensions;

/// <summary>
/// Reads a value Bento sends either as a JSON string that holds JSON (<c>"{\"condition\":\"AND\"}"</c>) or as the JSON
/// itself (<c>{ "condition": "AND" }</c>) into one string with the JSON text. Segments' <c>visitor_event_query</c> is
/// documented as a string, while older API descriptions show an object; this keeps both readable. Writes a JSON string.
/// </summary>
public sealed class JsonTextConverter : JsonConverter<string?>
{
    public override bool HandleNull => true;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.String:
                return reader.GetString();
            default:
                using (var document = JsonDocument.ParseValue(ref reader))
                {
                    return document.RootElement.GetRawText();
                }
        }
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value == null) writer.WriteNullValue();
        else writer.WriteStringValue(value);
    }
}
