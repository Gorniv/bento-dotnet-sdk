using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Attributes of a saved segment (<see href="https://bentonow.com/docs/segments_api" />). Segments come as
/// <see cref="BentoResource{TAttributes}"/> records with <c>type</c> <c>"segments"</c>; the record id (such as
/// <c>seg_12345</c>) is what broadcasts and searches take as <c>segment_id</c>.
/// </summary>
public record SegmentAttributes
{
    /// <summary>Segment name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Segment description; null or empty when none is set.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; init; }

    /// <summary>
    /// The saved segment rules as JSON text (<c>{ "condition": "AND" | "OR", "rules": [ … ] }</c>). Bento sends it as a JSON
    /// string; an object is read into the same text. Use <see cref="ParseVisitorEventQuery"/> to read the rules, and send it
    /// back as is in <see cref="SegmentUpdateRequest.VisitorEventQuery"/> after editing. May be null.
    /// </summary>
    [JsonPropertyName("visitor_event_query")]
    [JsonConverter(typeof(JsonTextConverter))]
    public string? VisitorEventQuery { get; init; }

    /// <summary>When the segment was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the segment was last updated; may be null.</summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>
    /// Parses <see cref="VisitorEventQuery"/>; null when it is null or blank.
    /// </summary>
    /// <exception cref="JsonException">The text is not valid JSON.</exception>
    public JsonElement? ParseVisitorEventQuery()
    {
        if (string.IsNullOrWhiteSpace(VisitorEventQuery)) return null;
        using var document = JsonDocument.Parse(VisitorEventQuery!);
        return document.RootElement.Clone();
    }
}

/// <summary>Answer of Match Segment: whether one email address is in a segment.</summary>
public record SegmentMatch
{
    /// <summary>Segment id that was checked.</summary>
    [JsonPropertyName("segment_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? SegmentId { get; init; }

    /// <summary>The email address as Bento normalized and checked it.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>
    /// True when the subscriber matches the segment. False also when the email is not a subscriber on this site.
    /// </summary>
    [JsonPropertyName("match")]
    public bool Match { get; init; }
}
