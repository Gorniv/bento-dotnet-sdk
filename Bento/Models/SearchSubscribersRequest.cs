using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// Filters of Search Subscribers (<c>GET fetch/search</c>, up to 100 records per page).
/// A team admin has to turn on "Allow Export and Search API" in Settings > Security (on by default for Enterprise);
/// otherwise Bento answers 422. To read every match of a large list use Export Subscribers instead.
/// See <see href="https://bentonow.com/docs/subscribers#search-subscribers" />.
/// </summary>
public record SearchSubscribersRequest
{
    /// <summary>Page number, from 1 (required).</summary>
    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;

    /// <summary>Tag names; subscribers must have them.</summary>
    [JsonPropertyName("tags")]
    public IEnumerable<string>? Tags { get; init; }

    /// <summary>Only subscribers in this segment.</summary>
    [JsonPropertyName("segment_id")]
    public string? SegmentId { get; init; }

    [JsonPropertyName("created_at")]
    public DateFilter? CreatedAt { get; init; }

    [JsonPropertyName("updated_at")]
    public DateFilter? UpdatedAt { get; init; }

    [JsonPropertyName("last_event_at")]
    public DateFilter? LastEventAt { get; init; }

    [JsonPropertyName("unsubscribed_at")]
    public DateFilter? UnsubscribedAt { get; init; }
}

/// <summary>
/// Date range of a subscriber filter. Use absolute ISO 8601 dates (<c>2026-01-01T00:00:00Z</c>): Bento also reads phrases
/// like "1 week ago", but then the window moves between requests.
/// </summary>
public record DateFilter
{
    /// <summary>After this date.</summary>
    [JsonPropertyName("gt")]
    public string? Gt { get; init; }

    /// <summary>Before this date.</summary>
    [JsonPropertyName("lt")]
    public string? Lt { get; init; }
}

/// <summary>Find Subscriber by email, or by UUID instead.</summary>
public record FindSubscriberRequest
{
    /// <summary>Email address (required when <see cref="Uuid"/> is not set).</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Subscriber UUID, used in place of the email.</summary>
    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }
}
