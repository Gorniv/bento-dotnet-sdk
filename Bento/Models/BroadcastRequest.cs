using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Broadcast content types.</summary>
public static class BroadcastTypes
{
    /// <summary>Bento's CSS around the content.</summary>
    public const string Plain = "plain";

    /// <summary>Your own HTML as is.</summary>
    public const string Raw = "raw";
}

/// <summary>Broadcast statuses for the <c>status</c> filter of Get Broadcasts.</summary>
public static class BroadcastStatuses
{
    public const string Sent = "sent";
    public const string Draft = "draft";
    public const string Sending = "sending";
    public const string Scheduled = "scheduled";
    public const string Paused = "paused";
    public const string Canceled = "canceled";
}

/// <summary>
/// A broadcast for Create Broadcasts (<c>batch/broadcasts</c>, up to 15 per request). Without <c>approved: true</c> it stays a
/// draft. Sender: <paramref name="From"/> (an author's email) or <see cref="AuthorId"/>, not both.
/// See <see href="https://bentonow.com/docs/broadcasts#create-broadcasts" />.
/// </summary>
/// <param name="Name">Campaign name (required).</param>
/// <param name="Subject">Subject line (required); supports Liquid.</param>
/// <param name="Content">Email body (required); supports Liquid. Marketing content needs <c>{{ visitor.unsubscribe_url }}</c>.</param>
/// <param name="Type"><see cref="BroadcastTypes.Plain"/> or <see cref="BroadcastTypes.Raw"/>.</param>
/// <param name="From">Sender; must be an author of the account. Null when <see cref="AuthorId"/> is used.</param>
/// <param name="InclusiveTags">Comma-separated tag names a subscriber must all have (first 20 used, case-sensitive).</param>
/// <param name="ExclusiveTags">Comma-separated tag names that exclude a subscriber who has any of them.</param>
/// <param name="SegmentId">Segment to send to.</param>
/// <param name="BatchSizePerHour">Emails per hour.</param>
/// <param name="SendAt">When to send; required with <paramref name="Approved"/> = true.</param>
/// <param name="Approved">True schedules the broadcast for <paramref name="SendAt"/>; otherwise it stays a draft.</param>
public record BroadcastRequest(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("content")] string Content,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("from")] ContactInfo? From,
    [property: JsonPropertyName("inclusive_tags")] string? InclusiveTags = null,
    [property: JsonPropertyName("exclusive_tags")] string? ExclusiveTags = null,
    [property: JsonPropertyName("segment_id")] string? SegmentId = null,
    [property: JsonPropertyName("batch_size_per_hour")] int? BatchSizePerHour = null,
    [property: JsonPropertyName("send_at")] DateTime? SendAt = null,
    [property: JsonPropertyName("approved")] bool? Approved = null
)
{
    /// <summary>Sender by author id (from Get Authors) instead of <see cref="From"/>.</summary>
    [JsonPropertyName("author_id")]
    public int? AuthorId { get; init; }

    /// <summary>Preview text shown after the subject line.</summary>
    [JsonPropertyName("inbox_snippet")]
    public string? InboxSnippet { get; init; }
}

/// <summary>Request body of Create Broadcasts: <c>{ "broadcasts": [ … ] }</c>.</summary>
public record CreateBroadcastsRequest(
    [property: JsonPropertyName("broadcasts")] IEnumerable<BroadcastRequest> Broadcasts
);

/// <summary>Sender of a broadcast: an author of the account.</summary>
/// <param name="EmailAddress">Author email (required).</param>
/// <param name="Name">Display name.</param>
public record ContactInfo(
    [property: JsonPropertyName("email")] string EmailAddress,
    [property: JsonPropertyName("name")] string? Name = null
);

/// <summary>
/// Changes for Update Broadcast (<c>PATCH fetch/broadcasts/:id</c>); only set properties are sent. Works only before the broadcast
/// starts sending (409 for paused, sending, sent and canceled ones).
/// See <see href="https://bentonow.com/docs/broadcasts#update-broadcast" />.
/// </summary>
public record BroadcastUpdate
{
    public string? Name { get; init; }

    /// <summary>Subject line; supports Liquid.</summary>
    public string? Subject { get; init; }

    /// <summary>Email body; supports Liquid. Set <see cref="Type"/> too to replace a body built in the visual editor.</summary>
    public string? Content { get; init; }

    /// <summary><see cref="BroadcastTypes.Plain"/> or <see cref="BroadcastTypes.Raw"/>.</summary>
    public string? Type { get; init; }

    public string? PreviewText { get; init; }

    /// <summary>Author id from Get Authors.</summary>
    public int? AuthorId { get; init; }

    /// <summary>Segment to send to; see <see cref="RemoveSegment"/> to unlink it.</summary>
    public string? SegmentId { get; init; }

    /// <summary>True sends <c>segment_id: null</c>, which unlinks the segment.</summary>
    public bool RemoveSegment { get; init; }

    /// <summary>Replaces the tags a subscriber must all have; an empty list clears them.</summary>
    public IEnumerable<string>? InclusiveTags { get; init; }

    /// <summary>Replaces the tags that exclude a subscriber; an empty list clears them.</summary>
    public IEnumerable<string>? ExclusiveTags { get; init; }

    /// <summary>When to send; must be in the future.</summary>
    public DateTimeOffset? SendAt { get; init; }

    /// <summary>Emails per hour, 10–500,000.</summary>
    public int? BatchSizePerHour { get; init; }

    /// <summary>True approves (needs a future send time and a passing Liquid check), false unapproves.</summary>
    public bool? Approved { get; init; }
}
