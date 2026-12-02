using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// Attributes of a workflow proposal (<see href="https://bentonow.com/docs/workflows_api#workflow-proposals" />). Proposals
/// come as <see cref="BentoResource{TAttributes}"/> records with <c>type</c> <c>"workflow_proposal"</c> and an id such as
/// <c>prop_4k2m9xQ7tB1nR8cW3vZa</c>.
/// </summary>
public record WorkflowProposalAttributes
{
    /// <summary>Workflow the proposal is for.</summary>
    [JsonPropertyName("workflow_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? WorkflowId { get; init; }

    /// <summary>The summary shown to the reviewer.</summary>
    [JsonPropertyName("summary")]
    public string? Summary { get; init; }

    /// <summary>
    /// <c>pending</c> (waiting for review), <c>accepted</c> (applied by a person), <c>rejected</c> (dismissed, or removed to
    /// make room) or <c>stale</c> (the workflow was saved after the proposal was made: fetch it again and propose anew).
    /// </summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary><c>api</c> for proposals made through the API, <c>tanuki</c> for Bento's AI assistant.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; init; }

    /// <summary>Who made the proposal; may be null.</summary>
    [JsonPropertyName("created_by")]
    public WorkflowProposalAuthor? CreatedBy { get; init; }

    /// <summary>The workflow revision the proposal was made against.</summary>
    [JsonPropertyName("base_revision")]
    public string? BaseRevision { get; init; }

    /// <summary>When the proposal was created.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the proposal expires, 7 days after creation whatever its status.</summary>
    [JsonPropertyName("expires_at")]
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Opens the workflow in the Flow Builder with this proposal ready to review; share it with the approver.</summary>
    [JsonPropertyName("review_url")]
    public string? ReviewUrl { get; init; }

    /// <summary>The validated patch. Bento may correct small mistakes, so it can differ from what was sent.</summary>
    [JsonPropertyName("patch")]
    public JsonElement? Patch { get; init; }

    /// <summary>
    /// Validation notes that did not block the proposal, as Bento sends them (an array). Create Proposal only; null in
    /// Get Proposals and Get Proposal.
    /// </summary>
    [JsonPropertyName("warnings")]
    public JsonElement? Warnings { get; init; }
}

/// <summary>Who made a proposal. The Flow Builder shows <see cref="Label"/>.</summary>
public record WorkflowProposalAuthor
{
    /// <summary>Kind of author, such as <c>user</c> or <c>tanuki</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; init; }

    /// <summary>Author id (Bento sends a number).</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Display name.</summary>
    [JsonPropertyName("label")]
    public string? Label { get; init; }
}

/// <summary>
/// Error body of Create Proposal: <c>{ "error", "errors": [ … ], "revision" }</c>. On 409 (the workflow was saved after
/// <see cref="WorkflowProposalRequest.BaseRevision"/>) <see cref="Revision"/> holds the current revision: fetch the workflow
/// again and rebuild the patch. Read it from <see cref="BentoResponse{T}.Error"/> with <see cref="Parse"/>.
/// </summary>
public record WorkflowProposalError
{
    /// <summary>Summary of the problem, e.g. <c>Invalid proposal</c>.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    /// <summary>One message per problem; may be null.</summary>
    [JsonPropertyName("errors")]
    public List<string>? Errors { get; init; }

    /// <summary>The workflow's current revision; set on 409 only.</summary>
    [JsonPropertyName("revision")]
    public string? Revision { get; init; }

    /// <summary>Reads an error body; null when it is empty or not this JSON shape.</summary>
    public static WorkflowProposalError? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonSerializer.Deserialize<WorkflowProposalError>(json!, BentoJson.Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
