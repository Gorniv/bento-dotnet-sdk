using System;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// A new email for Create Sequence Email (<c>POST /v1/fetch/sequences/:id/emails/templates</c>,
/// <see href="https://bentonow.com/docs/sequences_api" />). Unset optional properties are not sent.
/// </summary>
/// <param name="Subject">Subject line (required).</param>
/// <param name="Html">HTML body (required); Liquid such as <c>{{ visitor.first_name }}</c> is allowed.</param>
public record SequenceEmailRequest(
    [property: JsonPropertyName("subject")] string Subject,
    [property: JsonPropertyName("html")] string Html)
{
    /// <summary>Highest <see cref="DelayIntervalCount"/> Bento accepts.</summary>
    public const int MaxDelayIntervalCount = 999;

    /// <summary>
    /// Delay unit, one of <see cref="SequenceDelayInterval"/>: <c>minutes</c>, <c>hours</c>, <c>days</c> or <c>months</c>.
    /// Set together with <see cref="DelayIntervalCount"/>.
    /// </summary>
    [JsonPropertyName("delay_interval")]
    public string? DelayInterval { get; init; }

    /// <summary>Delay amount, 1 to 999. Set together with <see cref="DelayInterval"/>.</summary>
    [JsonPropertyName("delay_interval_count")]
    public int? DelayIntervalCount { get; init; }

    /// <summary>Preview text shown in the inbox after the subject.</summary>
    [JsonPropertyName("inbox_snippet")]
    public string? InboxSnippet { get; init; }

    /// <summary>Editor mode, such as <c>plain</c> (Bento's default).</summary>
    [JsonPropertyName("editor_choice")]
    public string? EditorChoice { get; init; }

    /// <summary>CC address(es). Listed in the OpenAPI description, not on the docs page.</summary>
    [JsonPropertyName("cc")]
    public string? Cc { get; init; }

    /// <summary>BCC address(es). Listed in the OpenAPI description, not on the docs page.</summary>
    [JsonPropertyName("bcc")]
    public string? Bcc { get; init; }

    /// <summary>"To" override. Listed in the OpenAPI description, not on the docs page.</summary>
    [JsonPropertyName("to")]
    public string? To { get; init; }

    /// <summary>Checks the required fields and the delay rules.</summary>
    /// <exception cref="ArgumentException">
    /// Blank subject or HTML, an unknown delay unit, a count outside 1–999, or only one of the two delay fields.
    /// </exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Subject))
            throw new ArgumentException("Subject is required.", nameof(Subject));
        if (string.IsNullOrWhiteSpace(Html))
            throw new ArgumentException("HTML is required.", nameof(Html));
        if (DelayInterval != null && !SequenceDelayInterval.IsValid(DelayInterval))
            throw new ArgumentException("delay_interval must be minutes, hours, days or months.", nameof(DelayInterval));
        if (DelayIntervalCount.HasValue && (DelayIntervalCount.Value < 1 || DelayIntervalCount.Value > MaxDelayIntervalCount))
            throw new ArgumentException($"delay_interval_count must be between 1 and {MaxDelayIntervalCount}.", nameof(DelayIntervalCount));
        if ((DelayInterval == null) != (DelayIntervalCount == null))
            throw new ArgumentException("delay_interval and delay_interval_count must be set together.",
                DelayInterval == null ? nameof(DelayInterval) : nameof(DelayIntervalCount));
    }
}

/// <summary>Delay units of a sequence email (<see cref="SequenceEmailRequest.DelayInterval"/>).</summary>
public static class SequenceDelayInterval
{
    public const string Minutes = "minutes";
    public const string Hours = "hours";
    public const string Days = "days";
    public const string Months = "months";

    /// <summary>True for one of the four units (lower case, as Bento expects).</summary>
    public static bool IsValid(string? value) => value == Minutes || value == Hours || value == Days || value == Months;
}
