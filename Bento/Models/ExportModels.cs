using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Filters of Export Subscribers (<c>GET fetch/exports</c>). Send the same filters on every page: a cursor works only with the
/// filters it was created for. Unsubscribed subscribers are included; filter with <see cref="UnsubscribedAt"/> if needed.
/// See <see href="https://bentonow.com/docs/subscribers#export-subscribers" />.
/// </summary>
public record SubscriberExportRequest
{
    /// <summary>Subscribers per page, 1–1000 (Bento's default is 500).</summary>
    public int? Limit { get; init; }

    /// <summary>Leave empty on the first page, then pass <see cref="ExportMeta.NextCursor"/>.</summary>
    public string? Cursor { get; init; }

    /// <summary>Tag names; subscribers must have them.</summary>
    public IEnumerable<string>? Tags { get; init; }

    /// <summary>Only subscribers in this segment (404 when the segment is not on the site).</summary>
    public string? SegmentId { get; init; }

    /// <summary>Use absolute ISO 8601 dates, e.g. <c>2026-01-01T00:00:00Z</c>.</summary>
    public DateFilter? CreatedAt { get; init; }

    public DateFilter? UpdatedAt { get; init; }

    public DateFilter? LastEventAt { get; init; }

    public DateFilter? UnsubscribedAt { get; init; }
}

/// <summary>One page of an export. A page may be short or even empty: keep going until <see cref="ExportMeta.NextCursor"/> is null.</summary>
public record ExportPage<T>
{
    [JsonPropertyName("data")]
    public List<T>? Data { get; init; }

    [JsonPropertyName("meta")]
    public ExportMeta? Meta { get; init; }
}

public record ExportMeta
{
    /// <summary>Cursor of the next page; null when the export is finished.</summary>
    [JsonPropertyName("next_cursor")]
    public string? NextCursor { get; init; }

    /// <summary>Page size Bento used.</summary>
    [JsonPropertyName("limit")]
    public int? Limit { get; init; }

    /// <summary>
    /// Events export only: true when the export reached 10,000 events. Stop and start a new export for the rest
    /// (a later <c>created_at</c> window).
    /// </summary>
    [JsonPropertyName("truncated")]
    public bool? Truncated { get; init; }
}

/// <summary>
/// Filters of Export Events (<c>GET fetch/exports/events</c>): one event type, oldest first, up to 10,000 events per export.
/// Request the next page within 5 minutes; a cursor expires after that.
/// See <see href="https://bentonow.com/docs/events_api#export-events" />.
/// </summary>
public record EventExportRequest
{
    /// <summary>Exact event name, e.g. <c>$purchase</c> (required, case-sensitive).</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>Events per page, 1–1000 (Bento's default is 500).</summary>
    public int? Limit { get; init; }

    /// <summary>Leave empty on the first page, then pass <see cref="ExportMeta.NextCursor"/>.</summary>
    public string? Cursor { get; init; }

    /// <summary>When Bento recorded the event.</summary>
    public EventTimeFilter? CreatedAt { get; init; }
}

/// <summary>Time window of Export Events; the client writes the times in ISO 8601 with their offset.</summary>
public record EventTimeFilter
{
    public DateTimeOffset? Gt { get; init; }

    public DateTimeOffset? Gte { get; init; }

    public DateTimeOffset? Lt { get; init; }

    public DateTimeOffset? Lte { get; init; }
}

/// <summary>An exported event (<c>type: "events"</c>).</summary>
public record ExportedEventAttributes
{
    [JsonPropertyName("uuid")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Uuid { get; init; }

    /// <summary>Event name.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Subscriber email; null for anonymous visitors.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("visitor_uuid")]
    public string? VisitorUuid { get; init; }

    /// <summary>When Bento recorded the event; exports are ordered and filtered by it.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the event happened (the <c>date</c> sent with it, if any).</summary>
    [JsonPropertyName("happened_at")]
    public DateTimeOffset? HappenedAt { get; init; }

    /// <summary>Event payload: <c>type</c> and <c>details</c>.</summary>
    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }
}
