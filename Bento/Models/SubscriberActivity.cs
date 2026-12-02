using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Get Subscriber Activity: engagement summary and the latest events of one subscriber
/// (<c>data.type: "subscriber_activity"</c>, <c>data.id</c> is the subscriber UUID).
/// See <see href="https://bentonow.com/docs/subscribers#get-subscriber-activity" />.
/// </summary>
public record SubscriberActivityAttributes
{
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }

    [JsonPropertyName("summary")]
    public SubscriberActivitySummary? Summary { get; init; }

    /// <summary>Latest events, newest first (up to the requested limit).</summary>
    [JsonPropertyName("recent_events")]
    public List<SubscriberActivityEvent>? RecentEvents { get; init; }
}

/// <summary>Counters and last-seen times; each time is null when it never happened.</summary>
public record SubscriberActivitySummary
{
    /// <summary>Number of events; Bento sends null for a subscriber who never had one.</summary>
    [JsonPropertyName("event_count")]
    public int? EventCount { get; init; }

    [JsonPropertyName("last_event_at")]
    public DateTimeOffset? LastEventAt { get; init; }

    [JsonPropertyName("last_email_opened_at")]
    public DateTimeOffset? LastEmailOpenedAt { get; init; }

    [JsonPropertyName("last_email_clicked_at")]
    public DateTimeOffset? LastEmailClickedAt { get; init; }

    [JsonPropertyName("last_visit_at")]
    public DateTimeOffset? LastVisitAt { get; init; }

    /// <summary>The latest engagement (an event, <c>$open</c> or <c>$click</c>); null when there is none.</summary>
    [JsonPropertyName("last_engagement")]
    public SubscriberEngagement? LastEngagement { get; init; }
}

public record SubscriberEngagement
{
    /// <summary>Event name, <c>$open</c> or <c>$click</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("at")]
    public DateTimeOffset? At { get; init; }
}

public record SubscriberActivityEvent
{
    [JsonPropertyName("uuid")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Uuid { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("happened_at")]
    public DateTimeOffset? HappenedAt { get; init; }

    /// <summary>Event payload.</summary>
    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }
}
