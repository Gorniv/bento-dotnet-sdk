using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Attributes of a workflow (flow) (<see href="https://bentonow.com/docs/workflows_api" />). Workflows come as
/// <see cref="BentoResource{TAttributes}"/> records with <c>type</c> <c>"workflow"</c> and an id such as <c>flow_abc123</c>.
/// Get Workflows fills only <see cref="Name"/>, <see cref="CreatedAt"/> and <see cref="EmailTemplates"/>; the other
/// properties come from Get Workflow and are null in the list.
/// </summary>
public record WorkflowAttributes
{
    /// <summary>Workflow name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary><c>live</c>, <c>draft</c> or <c>deleted</c>. Get Workflow only.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>When the workflow was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the workflow was last saved. Get Workflow only.</summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>
    /// Hash (16 characters) of the saved workflow; changes on every save. Pass it as
    /// <see cref="WorkflowProposalRequest.BaseRevision"/>. Get Workflow only.
    /// </summary>
    [JsonPropertyName("diagram_revision")]
    public string? DiagramRevision { get; init; }

    /// <summary>Email templates the workflow sends, with their stats; may be null.</summary>
    [JsonPropertyName("email_templates")]
    public List<WorkflowEmailTemplate>? EmailTemplates { get; init; }

    /// <summary>Entry points of the workflow. Get Workflow only.</summary>
    [JsonPropertyName("triggers")]
    public List<WorkflowNode>? Triggers { get; init; }

    /// <summary>Every step of the workflow. Canvas notes and boxes are not returned. Get Workflow only.</summary>
    [JsonPropertyName("nodes")]
    public List<WorkflowNode>? Nodes { get; init; }
}

/// <summary>An email template a workflow uses, as Get Workflows and Get Workflow list it.</summary>
public record WorkflowEmailTemplate
{
    /// <summary>Email template id (Bento sends a number).</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Subject line.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }

    /// <summary>
    /// Stats as Bento sends them, e.g. <c>{ "recipients": 1200, "open_rate": 61.2, "click_rate": 18.4 }</c>. The keys are
    /// not fixed, and the docs' examples show rates both as percentages and as fractions. May be null.
    /// </summary>
    [JsonPropertyName("stats")]
    public JsonElement? Stats { get; init; }
}

/// <summary>
/// A trigger or a step of a workflow (Get Workflow). Triggers have the same shape without <see cref="EmailTemplate"/> and
/// <see cref="Sequence"/>.
/// </summary>
public record WorkflowNode
{
    /// <summary>
    /// Node id: the Flow Builder's canvas id, such as <c>node-email-1</c>. The keys of <see cref="WorkflowStats.Nodes"/> and
    /// the ids in a <see cref="WorkflowPatch"/>.
    /// </summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>
    /// Step type, such as <c>email_template</c>, <c>delay</c>, <c>true_falseV2</c>, <c>tag</c> or <c>sequence</c>; trigger
    /// type, such as <c>simpleEventTrigger</c>.
    /// </summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Name shown in the Flow Builder.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>
    /// Array of next-node links: <c>{ "to": id }</c> for linear steps, <c>{ "true": id }</c> and <c>{ "false": id }</c> for
    /// branches, branch labels as keys for other splits. Empty for the last step; may be null.
    /// </summary>
    [JsonPropertyName("transitions")]
    public JsonElement? Transitions { get; init; }

    /// <summary>
    /// Step settings, e.g. <c>{ "delay_interval_count": "2", "delay_interval": "days" }</c>. Webhook URLs, headers, payloads
    /// and API keys are never returned. May be null.
    /// </summary>
    [JsonPropertyName("config")]
    public JsonElement? Config { get; init; }

    /// <summary>The email of an email step (id and subject); null on other steps.</summary>
    [JsonPropertyName("email_template")]
    public WorkflowNodeEmailTemplate? EmailTemplate { get; init; }

    /// <summary>The sequence of a sequence step (id and name); null on other steps.</summary>
    [JsonPropertyName("sequence")]
    public WorkflowNodeSequence? Sequence { get; init; }
}

/// <summary>The email of an email step. Fetch its body with the Email Templates API.</summary>
public record WorkflowNodeEmailTemplate
{
    /// <summary>Email template id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Subject line.</summary>
    [JsonPropertyName("subject")]
    public string? Subject { get; init; }
}

/// <summary>The sequence of a sequence step.</summary>
public record WorkflowNodeSequence
{
    /// <summary>Sequence id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Sequence name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
