using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Attributes of a sequence (<see href="https://bentonow.com/docs/sequences_api" />). Sequences come as
/// <see cref="BentoResource{TAttributes}"/> records with <c>type</c> <c>"sequence"</c>; the record id is the <c>:id</c>
/// for Create Sequence Email.
/// </summary>
public record SequenceAttributes
{
    /// <summary>Sequence name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>When the sequence was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>The sequence's emails with their stats; may be null or empty.</summary>
    [JsonPropertyName("email_templates")]
    public List<SequenceEmailTemplate>? EmailTemplates { get; init; }
}

/// <summary>An email of a sequence as Get Sequences lists it.</summary>
public record SequenceEmailTemplate
{
    /// <summary>Email template id (Bento sends a number); use it with the Email Templates API.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Subject line.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>
    /// Performance stats as Bento sends them, e.g. <c>{ "open_rate": 0.45, "click_rate": 0.12 }</c>; the keys are not
    /// fixed. Null for emails without stats.
    /// </summary>
    [JsonPropertyName("stats")]
    public JsonElement? Stats { get; init; }

    /// <summary>Position in the sequence when Bento sends it (listed in the OpenAPI description only); may be null.</summary>
    [JsonPropertyName("display_order")]
    public int? DisplayOrder { get; init; }
}

/// <summary>
/// Attributes of the email template Create Sequence Email returns (a <see cref="BentoResource{TAttributes}"/> with
/// <c>type</c> <c>"email_template"</c> and a numeric id).
/// </summary>
public record SequenceEmailTemplateAttributes
{
    /// <summary>Template name; Bento sets it from the subject.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Subject line.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>HTML body.</summary>
    [JsonPropertyName("html")]
    public string? Html { get; init; }

    /// <summary>When the template was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Performance stats; null for a new template.</summary>
    [JsonPropertyName("stats")]
    public JsonElement? Stats { get; init; }
}
