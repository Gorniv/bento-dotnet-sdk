using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Attributes of an email template (<c>data.type: "email_template"</c>), returned by Get and Update Email Template.
/// See <see href="https://bentonow.com/docs/email_templates_api#the-email-template-model" />.
/// </summary>
public record EmailTemplateAttributes
{
    /// <summary>Template id (the same as <c>data.id</c>).</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Template name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Subject line (may contain Liquid).</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>Preview text shown after the subject line; null when the template has none.</summary>
    [JsonPropertyName("inbox_snippet")]
    public string? InboxSnippet { get; init; }

    /// <summary>Id of the author the template sends from; null when no author is set.</summary>
    [JsonPropertyName("author_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? AuthorId { get; init; }

    /// <summary>Template HTML.</summary>
    [JsonPropertyName("html")]
    public string? Html { get; init; }

    /// <summary>When the template was created.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Performance stats; null when Bento has none for the template.</summary>
    [JsonPropertyName("stats")]
    public EmailTemplateStats? Stats { get; init; }
}

/// <summary>Performance stats of an email template. The docs list <c>open_rate</c> and <c>click_rate</c>; other keys land in <see cref="Other"/>.</summary>
public record EmailTemplateStats
{
    /// <summary>Share of recipients who opened (e.g. <c>0.45</c>); null when not reported.</summary>
    [JsonPropertyName("open_rate")]
    public double? OpenRate { get; init; }

    /// <summary>Share of recipients who clicked a link (e.g. <c>0.12</c>); null when not reported.</summary>
    [JsonPropertyName("click_rate")]
    public double? ClickRate { get; init; }

    /// <summary>Stats keys the docs do not list; null when there are none.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }
}

/// <summary>
/// Render Email result (<c>data.type: "email_render"</c>). Broken Liquid still comes back as HTTP 200 with
/// <see cref="Valid"/> false, so check <see cref="Valid"/> and <see cref="Errors"/>.
/// See <see href="https://bentonow.com/docs/email_templates_api#render-email" />.
/// </summary>
public record EmailRenderAttributes
{
    /// <summary>True when there are no errors.</summary>
    [JsonPropertyName("valid")]
    public bool Valid { get; init; }

    /// <summary>
    /// Problems that block sending (test sends and approval). Liquid syntax errors have <c>field</c> <c>subject</c>,
    /// <c>preview_text</c> or <c>html</c> and a line; send checks have <c>field</c> <c>email</c> or <c>url_parameters</c> and a null line.
    /// </summary>
    [JsonPropertyName("errors")]
    public List<EmailRenderIssue>? Errors { get; init; }

    /// <summary>Problems that do not block sending, such as an undefined variable or filter; empty when there are errors.</summary>
    [JsonPropertyName("warnings")]
    public List<EmailRenderIssue>? Warnings { get; init; }

    /// <summary>The rendered email; null when errors stop rendering.</summary>
    [JsonPropertyName("rendered")]
    public RenderedEmail? Rendered { get; init; }

    /// <summary>Email address of the subscriber Bento rendered as.</summary>
    [JsonPropertyName("rendered_as")]
    public string? RenderedAs { get; init; }
}

/// <summary>One render error or warning.</summary>
public record EmailRenderIssue
{
    /// <summary>Where the problem is: <c>subject</c>, <c>preview_text</c>, <c>html</c>, <c>email</c> or <c>url_parameters</c>.</summary>
    [JsonPropertyName("field")]
    public string? Field { get; init; }

    /// <summary>Line number in <see cref="Field"/>; null for send checks (<c>email</c>, <c>url_parameters</c>).</summary>
    [JsonPropertyName("line")]
    public int? Line { get; init; }

    /// <summary>What is wrong, e.g. <c>Undefined variable: visitor.fist_name</c>.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}

/// <summary>An email as Bento rendered it for one subscriber.</summary>
public record RenderedEmail
{
    /// <summary>Rendered subject line.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>Rendered preview text; null or empty when the email has none.</summary>
    [JsonPropertyName("preview_text")]
    public string? PreviewText { get; init; }

    /// <summary>Rendered HTML.</summary>
    [JsonPropertyName("html")]
    public string? Html { get; init; }

    /// <summary>Plain-text version.</summary>
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>Sender, e.g. <c>Acme Team &lt;team@acme.com&gt;</c>.</summary>
    [JsonPropertyName("from")]
    public string? From { get; init; }

    /// <summary>Recipient address.</summary>
    [JsonPropertyName("to")]
    public string? To { get; init; }
}

/// <summary>
/// Send Test Email result (<c>data.type: "email_test"</c>; <c>data.id</c> is the first delivery's job id). Delivery runs in the
/// background, so there is no message id. Recipients over the daily preview limit are left out of <see cref="Deliveries"/>:
/// compare it with the requested <c>to</c> to see who was skipped.
/// See <see href="https://bentonow.com/docs/email_templates_api#send-test-email" />.
/// </summary>
public record EmailTestAttributes
{
    /// <summary><c>queued</c> when the test emails were accepted.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>One entry per queued recipient.</summary>
    [JsonPropertyName("deliveries")]
    public List<EmailTestDelivery>? Deliveries { get; init; }

    /// <summary>The rendered email, as in Render Email.</summary>
    [JsonPropertyName("rendered")]
    public RenderedEmail? Rendered { get; init; }

    /// <summary>Render warnings that did not block the send.</summary>
    [JsonPropertyName("warnings")]
    public List<EmailRenderIssue>? Warnings { get; init; }
}

/// <summary>One queued test email.</summary>
public record EmailTestDelivery
{
    /// <summary>Recipient address.</summary>
    [JsonPropertyName("to")]
    public string? To { get; init; }

    /// <summary>Delivery status, e.g. <c>queued</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>Id of the background job that sends this copy.</summary>
    [JsonPropertyName("job_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? JobId { get; init; }

    /// <summary>When the copy was queued.</summary>
    [JsonPropertyName("queued_at")]
    public DateTimeOffset? QueuedAt { get; init; }
}
