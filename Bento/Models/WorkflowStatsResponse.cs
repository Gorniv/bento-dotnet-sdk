using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Answer of Get Workflow Stats (<see href="https://bentonow.com/docs/workflows_api" />): per-step entries and email stats
/// for one workflow over a window. Plain JSON, not wrapped in <c>data</c>. Bento caches it for about 10 minutes.
/// </summary>
public record WorkflowStats
{
    /// <summary>Workflow id.</summary>
    [JsonPropertyName("workflow_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? WorkflowId { get; init; }

    /// <summary>The reporting window.</summary>
    [JsonPropertyName("window")]
    public WorkflowStatsWindow? Window { get; init; }

    /// <summary>Totals across all steps.</summary>
    [JsonPropertyName("totals")]
    public WorkflowStatsTotals? Totals { get; init; }

    /// <summary>Per-step stats keyed by node id (<see cref="WorkflowNode.Id"/> from Get Workflow); may be null.</summary>
    [JsonPropertyName("nodes")]
    public Dictionary<string, WorkflowNodeStats>? Nodes { get; init; }
}

/// <summary>Start and end of a stats window.</summary>
public record WorkflowStatsWindow
{
    [JsonPropertyName("start")]
    public DateTimeOffset? Start { get; init; }

    [JsonPropertyName("end")]
    public DateTimeOffset? End { get; init; }
}

/// <summary>Totals of a stats window.</summary>
public record WorkflowStatsTotals
{
    /// <summary>Sum of entries across all steps.</summary>
    [JsonPropertyName("node_entries")]
    public long NodeEntries { get; init; }
}

/// <summary>Stats of one workflow step.</summary>
public record WorkflowNodeStats
{
    /// <summary>Step type, such as <c>email_template</c>, <c>delay</c> or <c>sequence</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>How many times subscribers reached the step in the window.</summary>
    [JsonPropertyName("entered")]
    public long Entered { get; init; }

    /// <summary>Email stats; only on email steps, else null.</summary>
    [JsonPropertyName("email")]
    public WorkflowEmailStats? Email { get; init; }

    /// <summary>Sequence stats summed over the sequence's emails; only on sequence steps, else null.</summary>
    [JsonPropertyName("sequence")]
    public WorkflowSequenceStats? Sequence { get; init; }
}

/// <summary>Email stats of an email step.</summary>
public record WorkflowEmailStats
{
    /// <summary>Email template id.</summary>
    [JsonPropertyName("template_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? TemplateId { get; init; }

    [JsonPropertyName("sent")]
    public long Sent { get; init; }

    [JsonPropertyName("opened")]
    public long Opened { get; init; }

    [JsonPropertyName("clicked")]
    public long Clicked { get; init; }

    /// <summary>Open rate as a percentage with two decimals (61.17 means 61.17%); null if Bento sends none.</summary>
    [JsonPropertyName("open_rate")]
    public double? OpenRate { get; init; }

    /// <summary>Click rate as a percentage with two decimals; null if Bento sends none.</summary>
    [JsonPropertyName("click_rate")]
    public double? ClickRate { get; init; }

    /// <summary>Unsubscribes attributed to the email.</summary>
    [JsonPropertyName("unsubscribes")]
    public long Unsubscribes { get; init; }

    /// <summary>Conversions attributed to the email (shown as Sales in Email Viewer).</summary>
    [JsonPropertyName("unique_events")]
    public long UniqueEvents { get; init; }
}

/// <summary>
/// Stats of a sequence step, summed over the sequence's emails. When the sequence has more than 20 emails
/// <see cref="Skipped"/> is true and only <see cref="SequenceId"/> and <see cref="TemplateCount"/> are set; the counts are null.
/// </summary>
public record WorkflowSequenceStats
{
    /// <summary>Sequence id.</summary>
    [JsonPropertyName("sequence_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? SequenceId { get; init; }

    /// <summary>Number of emails in the sequence.</summary>
    [JsonPropertyName("template_count")]
    public int? TemplateCount { get; init; }

    /// <summary>True when the sequence has more than 20 emails and the counts were not computed; null or false otherwise.</summary>
    [JsonPropertyName("skipped")]
    public bool? Skipped { get; init; }

    [JsonPropertyName("sent")]
    public long? Sent { get; init; }

    [JsonPropertyName("opened")]
    public long? Opened { get; init; }

    [JsonPropertyName("clicked")]
    public long? Clicked { get; init; }

    [JsonPropertyName("unsubscribes")]
    public long? Unsubscribes { get; init; }

    [JsonPropertyName("unique_events")]
    public long? UniqueEvents { get; init; }
}
