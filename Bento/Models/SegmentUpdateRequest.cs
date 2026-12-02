using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Changes for Update Segment (<c>PATCH /v1/fetch/segments/:id</c>, <see href="https://bentonow.com/docs/segments_api" />).
/// Set only what should change: null properties are not sent and keep their saved value.
/// </summary>
public record SegmentUpdateRequest
{
    /// <summary>New name; must not be blank when set.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>New description; an empty string clears it.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>
    /// Replacement rules; they replace the saved query completely. Either the JSON text read from
    /// <see cref="SegmentAttributes.VisitorEventQuery"/> (a <see cref="string"/>, sent as a JSON string) or an object
    /// (<see cref="JsonElement"/>, <c>JsonNode</c>, a dictionary or any serializable object) with
    /// <c>{ "condition": "AND" | "OR", "rules": [ … ] }</c>. Groups nest up to 3 levels with at most 100 rules in total;
    /// Bento checks the rules and answers 422 with one message per problem.
    /// </summary>
    [JsonPropertyName("visitor_event_query")]
    public object? VisitorEventQuery { get; init; }

    /// <summary>Checks that something is set, that <see cref="Name"/> is not blank and that the query is a JSON object.</summary>
    /// <exception cref="ArgumentException">Nothing to change, a blank name, or a query that is not a JSON object.</exception>
    public void Validate()
    {
        if (Name == null && Description == null && VisitorEventQuery == null)
            throw new ArgumentException("Set at least one of name, description or visitor_event_query.");
        if (Name != null && string.IsNullOrWhiteSpace(Name))
            throw new ArgumentException("Segment name cannot be blank.", nameof(Name));
        if (VisitorEventQuery != null && !IsJsonObject(VisitorEventQuery))
            throw new ArgumentException("visitor_event_query must be a JSON object or a string with a JSON object.", nameof(VisitorEventQuery));
    }

    private static bool IsJsonObject(object value)
    {
        try
        {
            var element = JsonSerializer.SerializeToElement(value, value.GetType(), BentoJson.Options);
            if (element.ValueKind == JsonValueKind.String)
            {
                using var document = JsonDocument.Parse(element.GetString() ?? string.Empty);
                return document.RootElement.ValueKind == JsonValueKind.Object;
            }

            return element.ValueKind == JsonValueKind.Object;
        }
        catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is NotSupportedException)
        {
            return false;
        }
    }
}
