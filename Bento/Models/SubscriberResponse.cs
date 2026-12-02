using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// A subscriber record (<c>type: "visitors"</c>) as Find, Create, Search and Export return it.
/// See <see href="https://bentonow.com/docs/subscribers" />.
/// </summary>
public record SubscriberResponse
{
    /// <summary>Subscriber id; Bento sends it as a string or a number.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Record type, usually "visitors".</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("attributes")]
    public SubscriberAttributes? Attributes { get; init; }
}

/// <summary>Subscriber details. Fields that an endpoint does not return stay null.</summary>
public record SubscriberAttributes
{
    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Custom fields; values are <see cref="JsonElement"/>s.</summary>
    [JsonPropertyName("fields")]
    public Dictionary<string, object>? Fields { get; init; }

    /// <summary>Internal ids of the subscriber's tags (Bento sends them as strings or numbers).</summary>
    [JsonPropertyName("cached_tag_ids")]
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IEnumerable<string>? CachedTagIds { get; init; }

    /// <summary>Tag names (Find Subscriber).</summary>
    [JsonPropertyName("tags")]
    public IEnumerable<string>? Tags { get; init; }

    /// <summary>When the subscriber unsubscribed; null while subscribed.</summary>
    [JsonPropertyName("unsubscribed_at")]
    public string? UnsubscribedAt { get; init; }

    /// <summary>Why the subscriber unsubscribed, when known (Find Subscriber).</summary>
    [JsonPropertyName("unsubscribed_reason")]
    public string? UnsubscribedReason { get; init; }

    /// <summary>First referral, first page and campaign data (Find Subscriber).</summary>
    [JsonPropertyName("attribution")]
    public JsonElement? Attribution { get; init; }

    /// <summary>Dashboard URL of the subscriber.</summary>
    [JsonPropertyName("navigation_url")]
    public string? NavigationUrl { get; init; }

    /// <summary>When the subscriber was created (Export Subscribers).</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the subscriber was last updated (Export Subscribers).</summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>When the subscriber's latest event was tracked (Export Subscribers); null without events.</summary>
    [JsonPropertyName("last_event_at")]
    public DateTimeOffset? LastEventAt { get; init; }
}

/// <summary>One page of Search Subscribers (up to 100 records).</summary>
public record SearchSubscribersResponse
{
    [JsonPropertyName("data")]
    public IEnumerable<SubscriberResponse>? Data { get; init; }

    [JsonPropertyName("meta")]
    public SearchMetadata? Meta { get; init; }
}

/// <summary>Page number and the filters Bento resolved (tag names and their ids).</summary>
public record SearchMetadata
{
    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("query")]
    public JsonElement? Query { get; init; }
}

/// <summary>Answer of Import Subscribers: queued and rejected rows.</summary>
public record ImportSubscribersResponse
{
    /// <summary>Rows queued for import.</summary>
    [JsonPropertyName("results")]
    public int Results { get; init; }

    /// <summary>Rows Bento rejected.</summary>
    [JsonPropertyName("failed")]
    public int Failed { get; init; }

    /// <summary>Old name of <see cref="Results"/>; the API field is <c>results</c>.</summary>
    [JsonIgnore]
    [Obsolete("Use Results: Bento answers with \"results\" and \"failed\".")]
    public int Result => Results;
}
