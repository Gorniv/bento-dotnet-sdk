using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// A proposed change to a workflow for Create Proposal (<c>POST /v1/fetch/workflows/:id/proposals</c>,
/// <see href="https://bentonow.com/docs/workflows_api#workflow-proposals" />). Nothing changes until a person accepts it in
/// the Flow Builder.
/// </summary>
/// <param name="Summary">What the change does, for the reviewer; up to 500 characters.</param>
/// <param name="Patch">
/// The change in Bento's patch format: a <see cref="WorkflowPatch"/>, or any object that serializes to the same JSON
/// (<see cref="JsonElement"/>, <c>JsonNode</c>, a dictionary). Up to 64 KB of JSON and 200 changes; at least one change.
/// </param>
public record WorkflowProposalRequest(
    [property: JsonPropertyName("summary")] string Summary,
    [property: JsonPropertyName("patch")] object Patch)
{
    /// <summary>Longest summary Bento accepts.</summary>
    public const int MaxSummaryLength = 500;

    /// <summary>Largest patch Bento accepts, in bytes of JSON (64 KB).</summary>
    public const int MaxPatchBytes = 64 * 1024;

    /// <summary>Most changes (array items across all patch keys) Bento accepts in one patch.</summary>
    public const int MaxPatchChanges = 200;

    /// <summary>
    /// <see cref="WorkflowAttributes.DiagramRevision"/> from Get Workflow (recommended). When the workflow was saved since,
    /// Bento answers 409 instead of creating the proposal; when null, the proposal is made against the current revision.
    /// </summary>
    [JsonPropertyName("base_revision")]
    public string? BaseRevision { get; init; }

    /// <summary>Checks the summary, the base revision and the patch limits.</summary>
    /// <exception cref="ArgumentException">
    /// A blank or too long summary, a blank base revision, or a patch that is not a JSON object, has no changes, has more
    /// than 200 changes or is larger than 64 KB.
    /// </exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Summary))
            throw new ArgumentException("Summary is required.", nameof(Summary));
        if (CodePoints(Summary) > MaxSummaryLength)
            throw new ArgumentException($"Summary must be at most {MaxSummaryLength} characters.", nameof(Summary));
        if (BaseRevision != null && string.IsNullOrWhiteSpace(BaseRevision))
            throw new ArgumentException("base_revision cannot be blank; leave it null to use the current revision.", nameof(BaseRevision));
        if (Patch == null)
            throw new ArgumentException("Patch is required.", nameof(Patch));

        byte[] json;
        try
        {
            json = JsonSerializer.SerializeToUtf8Bytes(Patch, Patch.GetType(), BentoJson.Options);
        }
        catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is NotSupportedException)
        {
            throw new ArgumentException($"Patch cannot be serialized to JSON: {ex.Message}", nameof(Patch), ex);
        }

        if (json.Length > MaxPatchBytes)
            throw new ArgumentException($"Patch must be at most {MaxPatchBytes} bytes of JSON, got {json.Length}.", nameof(Patch));

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Patch must be a JSON object.", nameof(Patch));

        var changes = 0;
        foreach (var key in document.RootElement.EnumerateObject())
        {
            if (key.Value.ValueKind == JsonValueKind.Array) changes += key.Value.GetArrayLength();
        }

        if (changes == 0)
            throw new ArgumentException("Patch must contain at least one change.", nameof(Patch));
        if (changes > MaxPatchChanges)
            throw new ArgumentException($"Patch must have at most {MaxPatchChanges} changes, got {changes}.", nameof(Patch));
    }

    // Characters as Bento counts them: a surrogate pair (an emoji) is one character.
    private static int CodePoints(string text)
    {
        var count = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (!char.IsLowSurrogate(text[i]) || i == 0 || !char.IsHighSurrogate(text[i - 1])) count++;
        }

        return count;
    }
}

/// <summary>
/// A workflow change in Bento's patch format (<see href="https://bentonow.com/docs/workflows_api#the-patch-format" />).
/// Set only the lists you need; node ids are <see cref="WorkflowNode.Id"/> values from Get Workflow. Ids, ports and other
/// names are up to 100 characters.
/// </summary>
public record WorkflowPatch
{
    /// <summary>New steps. Every step except a trigger must connect with <c>insert_after</c> or <c>insert_before</c>.</summary>
    [JsonPropertyName("add_nodes")]
    public List<WorkflowPatchNode>? AddNodes { get; init; }

    /// <summary>Changes to existing steps' settings; send only the config keys that change.</summary>
    [JsonPropertyName("update_nodes")]
    public List<WorkflowPatchNodeUpdate>? UpdateNodes { get; init; }

    /// <summary>Ids of steps to remove; Bento reconnects the steps around them.</summary>
    [JsonPropertyName("remove_nodes")]
    public List<string>? RemoveNodes { get; init; }

    /// <summary>
    /// Reorders steps. Accepted, but the Flow Builder does not apply moves yet: remove the step and add it again instead.
    /// </summary>
    [JsonPropertyName("move_nodes")]
    public List<WorkflowPatchMove>? MoveNodes { get; init; }

    /// <summary>New connections.</summary>
    [JsonPropertyName("add_links")]
    public List<WorkflowPatchLink>? AddLinks { get; init; }

    /// <summary>Connections to remove: Bento removes whatever is connected to <c>from</c>/<c>fromPort</c>.</summary>
    [JsonPropertyName("remove_links")]
    public List<WorkflowPatchLink>? RemoveLinks { get; init; }

    /// <summary>Connections to repoint.</summary>
    [JsonPropertyName("update_links")]
    public List<WorkflowPatchLink>? UpdateLinks { get; init; }
}

/// <summary>A new step in <see cref="WorkflowPatch.AddNodes"/>.</summary>
/// <param name="Id">A new id you choose; it must not already be on the canvas.</param>
/// <param name="Type">Step type, such as <c>email_template</c>, <c>delay</c> or <c>tag</c>.</param>
public record WorkflowPatchNode(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type)
{
    /// <summary>
    /// Step settings, e.g. <c>{ "delay_interval_count": "2", "delay_interval": "days" }</c> (a delay needs both) or
    /// <c>{ "tag_name": "onboarded" }</c>. Any serializable object.
    /// </summary>
    [JsonPropertyName("config")]
    public object? Config { get; init; }

    /// <summary>Id of the step to attach after: an id on the canvas, or an earlier new id.</summary>
    [JsonPropertyName("insert_after")]
    public string? InsertAfter { get; init; }

    /// <summary>For split steps, the branch to attach to: <c>bottom_0</c> for true, <c>bottom_1</c> for false.</summary>
    [JsonPropertyName("insert_after_port")]
    public string? InsertAfterPort { get; init; }

    /// <summary>Id of the step to attach before.</summary>
    [JsonPropertyName("insert_before")]
    public string? InsertBefore { get; init; }
}

/// <summary>A settings change in <see cref="WorkflowPatch.UpdateNodes"/>.</summary>
/// <param name="Id">Id of the existing step.</param>
/// <param name="Config">Only the config keys that change, e.g. <c>{ "delay_interval_count": "3" }</c>.</param>
public record WorkflowPatchNodeUpdate(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("config")] object Config);

/// <summary>A move in <see cref="WorkflowPatch.MoveNodes"/>; set <see cref="MoveAfter"/> or <see cref="MoveBefore"/>.</summary>
/// <param name="Id">Id of the step to move.</param>
public record WorkflowPatchMove([property: JsonPropertyName("id")] string Id)
{
    [JsonPropertyName("move_after")]
    public string? MoveAfter { get; init; }

    [JsonPropertyName("move_before")]
    public string? MoveBefore { get; init; }
}

/// <summary>A connection in <see cref="WorkflowPatch.AddLinks"/>, <see cref="WorkflowPatch.RemoveLinks"/> or <see cref="WorkflowPatch.UpdateLinks"/>.</summary>
/// <param name="From">Id of the step the connection leaves.</param>
public record WorkflowPatchLink([property: JsonPropertyName("from")] string From)
{
    /// <summary>Id of the step the connection goes to; optional (for readability only) when removing.</summary>
    [JsonPropertyName("to")]
    public string? To { get; init; }

    /// <summary>Output of a split step, such as <c>bottom_0</c>; only for split steps. Sent as <c>fromPort</c>.</summary>
    [JsonPropertyName("fromPort")]
    public string? FromPort { get; init; }
}
