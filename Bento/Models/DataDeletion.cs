using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Result of a data deletion request.</summary>
public enum DataDeletionOutcome
{
    /// <summary>HTTP 202: accepted for anonymization (not done yet).</summary>
    Queued,

    /// <summary>HTTP 404 <c>visitor_not_found</c>: the email is not a subscriber of the site.</summary>
    NotFound
}

/// <summary>Answer of a data deletion request: <c>{ "status": "queued_for_anonymization" }</c> or <c>{ "error": "visitor_not_found" }</c>.</summary>
public record DataDeletionResponse
{
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}
