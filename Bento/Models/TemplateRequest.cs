using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// Changes for Update Email Template (<c>PATCH /v1/fetch/emails/templates/:id</c>), sent as <c>{ "email_template": { … } }</c>.
/// Only the properties you set are sent and changed; null properties keep their current value.
/// See <see href="https://bentonow.com/docs/email_templates_api#update-email-template" />.
/// </summary>
public record EmailTemplateUpdate
{
    /// <summary>New subject line (Liquid allowed); null keeps the current one.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>New HTML content; null keeps the current one.</summary>
    [JsonPropertyName("html")]
    public string? Html { get; init; }

    /// <summary>New preview text shown after the subject line (Bento also accepts it as <c>preview_text</c>); null keeps the current one.</summary>
    [JsonPropertyName("inbox_snippet")]
    public string? InboxSnippet { get; init; }

    /// <summary>Editor: <c>plain</c> (Bento's CSS) or <c>raw</c> (your own HTML). Null keeps the template's current editor.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Checks that at least one property is set and that <see cref="Type"/> is <c>plain</c> or <c>raw</c>.</summary>
    /// <exception cref="ArgumentException">Nothing to update, or an unknown <see cref="Type"/>.</exception>
    public void Validate()
    {
        if (Subject == null && Html == null && InboxSnippet == null && Type == null)
            throw new ArgumentException("Set at least one of Subject, Html, InboxSnippet or Type.", nameof(EmailTemplateUpdate));
        EmailRenderRequest.ValidateEditorType(Type, nameof(Type));
    }
}

/// <summary>
/// Body of Render Email (<c>POST /v1/fetch/emails/render</c>); also the content part of <see cref="EmailTestRequest"/>.
/// Set exactly one source: <see cref="TemplateId"/>, <see cref="BroadcastId"/>, or raw content (<see cref="Subject"/> and
/// <see cref="Html"/>, with optional <see cref="PreviewText"/> and <see cref="Type"/>). Raw content can't be combined with an id.
/// See <see href="https://bentonow.com/docs/email_templates_api#render-email" />.
/// </summary>
public record EmailRenderRequest
{
    /// <summary>Raw <c>subject</c>, <c>html</c> and <c>preview_text</c> together may be at most 512 KB (counted as UTF-8 bytes).</summary>
    public const int MaxRawContentBytes = 512 * 1024;

    /// <summary>Saved email template to render (numeric id, sent as a JSON number).</summary>
    [JsonPropertyName("template_id")]
    [JsonConverter(typeof(EmailSourceIdConverter))]
    public string? TemplateId { get; init; }

    /// <summary>Broadcast whose content to render: a numeric id (sent as a JSON number) or a <c>broadcast_…</c> id.</summary>
    [JsonPropertyName("broadcast_id")]
    [JsonConverter(typeof(EmailSourceIdConverter))]
    public string? BroadcastId { get; init; }

    /// <summary>Raw subject line; required together with <see cref="Html"/> for raw content.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>Raw HTML body; required together with <see cref="Subject"/> for raw content.</summary>
    [JsonPropertyName("html")]
    public string? Html { get; init; }

    /// <summary>Raw preview text; only allowed with raw content.</summary>
    [JsonPropertyName("preview_text")]
    public string? PreviewText { get; init; }

    /// <summary>Editor for raw content: <c>raw</c> (Bento's default, your own HTML) or <c>plain</c> (Bento's CSS); only allowed with raw content.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Render as this subscriber; when null Bento uses the site's sample subscriber.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>
    /// Checks the documented rules: exactly one source, raw content with both subject and html and at most
    /// <see cref="MaxRawContentBytes"/>, <see cref="PreviewText"/>/<see cref="Type"/> only with raw content, a known editor type.
    /// </summary>
    /// <exception cref="ArgumentException">The request breaks one of the rules.</exception>
    public virtual void Validate()
    {
        if (TemplateId != null && string.IsNullOrWhiteSpace(TemplateId))
            throw new ArgumentException("TemplateId cannot be empty.", nameof(TemplateId));
        if (BroadcastId != null && string.IsNullOrWhiteSpace(BroadcastId))
            throw new ArgumentException("BroadcastId cannot be empty.", nameof(BroadcastId));

        var raw = Subject != null || Html != null || PreviewText != null || Type != null;
        var sources = (TemplateId != null ? 1 : 0) + (BroadcastId != null ? 1 : 0) + (raw ? 1 : 0);
        if (sources == 0)
            throw new ArgumentException("Set one source: TemplateId, BroadcastId, or Subject and Html.", nameof(EmailRenderRequest));
        if (sources > 1)
            throw new ArgumentException(
                "Set exactly one source: TemplateId, BroadcastId, or raw content (Subject, Html, PreviewText, Type). Raw content can't be combined with an id.",
                nameof(EmailRenderRequest));

        if (raw)
        {
            if (string.IsNullOrWhiteSpace(Subject))
                throw new ArgumentException("Raw content needs Subject together with Html.", nameof(Subject));
            if (string.IsNullOrWhiteSpace(Html))
                throw new ArgumentException("Raw content needs Html together with Subject.", nameof(Html));
            ValidateEditorType(Type, nameof(Type));

            var size = Encoding.UTF8.GetByteCount(Subject) + Encoding.UTF8.GetByteCount(Html) +
                       (PreviewText == null ? 0 : Encoding.UTF8.GetByteCount(PreviewText));
            if (size > MaxRawContentBytes)
                throw new ArgumentException($"Raw Subject, Html and PreviewText together are {size} bytes; Bento accepts at most 512 KB.",
                    nameof(Html));
        }

        if (Email != null && string.IsNullOrWhiteSpace(Email))
            throw new ArgumentException("Email cannot be empty; leave it null to render as the sample subscriber.", nameof(Email));
    }

    internal static void ValidateEditorType(string? type, string paramName)
    {
        if (type != null && type != "raw" && type != "plain")
            throw new ArgumentException($"Type must be \"raw\" or \"plain\", got \"{type}\".", paramName);
    }
}

/// <summary>
/// Body of Send Test Email (<c>POST /v1/fetch/emails/test</c>): the same content source as <see cref="EmailRenderRequest"/>
/// plus 1 to 5 recipients. Each recipient must be a team member's own address or be on one of the site's sending domains
/// (free-mail domains never count); <c>aboutmy.email</c> addresses are rejected.
/// See <see href="https://bentonow.com/docs/email_templates_api#send-test-email" />.
/// </summary>
public record EmailTestRequest : EmailRenderRequest
{
    /// <summary>Most recipients one test send accepts.</summary>
    public const int MaxRecipients = 5;

    /// <summary>1 to 5 recipient addresses, sent as a JSON array.</summary>
    [JsonPropertyName("to")]
    public IReadOnlyList<string>? To { get; init; }

    /// <summary>Checks the content source as <see cref="EmailRenderRequest.Validate"/> does, then the recipients.</summary>
    /// <exception cref="ArgumentException">The content source is invalid, or <see cref="To"/> is empty, has more than 5 entries, or an entry that is not one address.</exception>
    public override void Validate()
    {
        base.Validate();

        if (To == null || To.Count == 0)
            throw new ArgumentException("To needs at least one recipient.", nameof(To));
        if (To.Count > MaxRecipients)
            throw new ArgumentException($"To has {To.Count} recipients; Bento accepts at most {MaxRecipients}.", nameof(To));
        foreach (var address in To)
        {
            if (string.IsNullOrWhiteSpace(address) || !address.Contains("@") || address.Contains(","))
                throw new ArgumentException($"Every To entry must be one email address, got \"{address}\".", nameof(To));
        }
    }
}

/// <summary>
/// Template and broadcast ids for render and test send: an all-digit id is written as a JSON number (the docs type
/// <c>template_id</c> as an integer), anything else (<c>broadcast_…</c>) as a string. Reads a string or a number.
/// </summary>
internal sealed class EmailSourceIdConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Extensions.FlexibleStringConverter.ReadValue(ref reader);

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value == null)
            writer.WriteNullValue();
        else if (value.All(c => c >= '0' && c <= '9') && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            writer.WriteNumberValue(number);
        else
            writer.WriteStringValue(value);
    }
}
