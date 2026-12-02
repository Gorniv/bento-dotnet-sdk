using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>A broadcast in Get Broadcasts. See <see href="https://bentonow.com/docs/broadcasts" />.</summary>
public record BroadcastResponse
{
    /// <summary>Broadcast id; Bento sends it as a string or a number.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("attributes")]
    public BroadcastAttributes Attributes { get; init; } = new();
}

public record BroadcastAttributes
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    /// <summary><c>draft</c>, <c>scheduled</c>, <c>paused</c>, <c>canceled</c>, <c>sending</c> or <c>sent</c>, when Bento sends it.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("share_url")]
    public string ShareUrl { get; init; } = string.Empty;

    /// <summary>The email. Drafts return only <see cref="BroadcastTemplate.TemplateId"/>; use Get Broadcast for their content.</summary>
    [JsonPropertyName("template")]
    public BroadcastTemplate Template { get; init; } = new();

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; init; }

    [JsonPropertyName("sent_final_batch_at")]
    public DateTime? SentFinalBatchAt { get; init; }

    [JsonPropertyName("send_at")]
    public DateTime? SendAt { get; init; }

    [JsonPropertyName("stats")]
    public BroadcastStats Stats { get; init; } = new();
}

public record BroadcastTemplate
{
    [JsonPropertyName("template_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TemplateId { get; init; }

    [JsonPropertyName("subject")]
    public string Subject { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("html")]
    public string Html { get; init; } = string.Empty;
}

/// <summary>Performance of a sent broadcast.</summary>
public record BroadcastStats
{
    [JsonPropertyName("open_rate")]
    public decimal OpenRate { get; init; }

    [JsonPropertyName("recipients")]
    public int? Recipients { get; init; }

    [JsonPropertyName("total_opens")]
    public int? TotalOpens { get; init; }

    [JsonPropertyName("total_clicks")]
    public int? TotalClicks { get; init; }

    /// <summary>Clicks per link.</summary>
    [JsonPropertyName("click_breakdown")]
    public JsonElement? ClickBreakdown { get; init; }

    [JsonPropertyName("unsubscribes")]
    public int? Unsubscribes { get; init; }

    [JsonPropertyName("spam")]
    public int? Spam { get; init; }
}

/// <summary>Answer of Create Broadcasts: created drafts or schedules, and the items Bento rejected.</summary>
public record BatchBroadcastResponse
{
    /// <summary>Broadcasts created.</summary>
    [JsonPropertyName("results")]
    public int Results { get; init; }

    /// <summary>Broadcasts rejected; see <see cref="Failures"/>.</summary>
    [JsonPropertyName("failed")]
    public int Failed { get; init; }

    [JsonPropertyName("broadcasts")]
    public List<CreatedBroadcast>? Broadcasts { get; init; }

    [JsonPropertyName("failures")]
    public List<BroadcastFailure>? Failures { get; init; }
}

public record CreatedBroadcast
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("template_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TemplateId { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Link to the broadcast in the Bento app.</summary>
    [JsonPropertyName("dashboard_url")]
    public string? DashboardUrl { get; init; }
}

public record BroadcastFailure
{
    /// <summary>Position of the item in the request.</summary>
    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

/// <summary>A page of Get Broadcasts (10 per page).</summary>
public record BroadcastListResponse
{
    [JsonPropertyName("data")]
    public BroadcastResponse[] Data { get; init; } = Array.Empty<BroadcastResponse>();
}

/// <summary>One broadcast with content, author, audience and schedule (Get Broadcast, Update Broadcast).</summary>
public record BroadcastDetailAttributes
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary><c>draft</c>, <c>scheduled</c>, <c>paused</c>, <c>canceled</c>, <c>sending</c> or <c>sent</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    [JsonPropertyName("preview_text")]
    public string? PreviewText { get; init; }

    [JsonPropertyName("html")]
    public string? Html { get; init; }

    [JsonPropertyName("template_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TemplateId { get; init; }

    [JsonPropertyName("author")]
    public BroadcastAuthor? Author { get; init; }

    [JsonPropertyName("audience")]
    public BroadcastAudience? Audience { get; init; }

    [JsonPropertyName("send_at")]
    public DateTimeOffset? SendAt { get; init; }

    /// <summary>When the broadcast was approved; null means it will not send.</summary>
    [JsonPropertyName("approved_at")]
    public DateTimeOffset? ApprovedAt { get; init; }

    [JsonPropertyName("batch_size_per_hour")]
    public int? BatchSizePerHour { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    [JsonPropertyName("sent_final_batch_at")]
    public DateTimeOffset? SentFinalBatchAt { get; init; }

    [JsonPropertyName("share_url")]
    public string? ShareUrl { get; init; }

    [JsonPropertyName("stats")]
    public BroadcastStats? Stats { get; init; }
}

public record BroadcastAuthor
{
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }
}

/// <summary>Who receives a broadcast.</summary>
public record BroadcastAudience
{
    [JsonPropertyName("segment_ids")]
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IEnumerable<string>? SegmentIds { get; init; }

    /// <summary>Tag names a subscriber must all have.</summary>
    [JsonPropertyName("inclusive_tags")]
    public List<string>? InclusiveTags { get; init; }

    /// <summary>Tag names that exclude a subscriber who has any of them.</summary>
    [JsonPropertyName("exclusive_tags")]
    public List<string>? ExclusiveTags { get; init; }

    /// <summary>Saved visitor query rules, or null.</summary>
    [JsonPropertyName("visitor_query")]
    public JsonElement? VisitorQuery { get; init; }
}

/// <summary>An author of the site (Get Authors); pass its id as <c>author_id</c> of a broadcast.</summary>
public record AuthorAttributes
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }
}
