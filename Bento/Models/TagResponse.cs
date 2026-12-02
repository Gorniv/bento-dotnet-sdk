using System;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>A tag (<c>type: "tags"</c>). See <see href="https://bentonow.com/docs/tags_api" />.</summary>
public record TagResponse
{
    /// <summary>Tag id (also the id in <c>cached_tag_ids</c> of subscribers); Bento sends it as a string or a number.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("attributes")]
    public TagAttributes? Attributes { get; init; }
}

public record TagAttributes
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; init; }

    /// <summary>When the tag was discarded; null for an active tag.</summary>
    [JsonPropertyName("discarded_at")]
    public DateTime? DiscardedAt { get; init; }

    [JsonPropertyName("site_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? SiteId { get; init; }
}

/// <summary>Answer of Delete Tag, e.g. <c>Tag (example) deleted successfully</c>.</summary>
public record TagDeleteResponse
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
