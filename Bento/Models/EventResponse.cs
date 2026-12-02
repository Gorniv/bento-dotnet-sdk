using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Answer of Create Events.</summary>
public class EventResponse
{
    /// <summary>Events accepted and queued.</summary>
    [JsonPropertyName("results")]
    public int Results { get; set; }

    /// <summary>Events Bento rejected.</summary>
    [JsonPropertyName("failed")]
    public int Failed { get; set; }

    /// <summary>Why events were rejected (index in the request and message; at most 20), when Bento sends it.</summary>
    [JsonPropertyName("errors")]
    public List<BatchItemError>? Errors { get; set; }
}

/// <summary>A rejected item of a batch request.</summary>
public record BatchItemError
{
    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }
}
