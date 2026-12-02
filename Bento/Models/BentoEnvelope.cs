using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>Bento's wrapper of a single record: <c>{ "data": { … } }</c>. <see cref="Data"/> is null when nothing matched.</summary>
public record BentoData<T>
{
    [JsonPropertyName("data")]
    public T? Data { get; init; }
}

/// <summary>Bento's wrapper of a list: <c>{ "data": [ … ], "meta": { … } }</c>.</summary>
public record BentoList<T>
{
    [JsonPropertyName("data")]
    public List<T>? Data { get; init; }

    /// <summary>Paging details when the endpoint returns them (shape differs per endpoint).</summary>
    [JsonPropertyName("meta")]
    public JsonElement? Meta { get; init; }
}

/// <summary>A JSON:API style record: <c>{ "id", "type", "attributes": { … } }</c>.</summary>
public record BentoResource<TAttributes>
{
    /// <summary>Record id; Bento sends it as a string or a number.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("attributes")]
    public TAttributes? Attributes { get; init; }
}

/// <summary>Answer of batch and command endpoints: how many items were accepted and how many failed.</summary>
public record BentoBatchResult
{
    /// <summary>Accepted (queued) items.</summary>
    [JsonPropertyName("results")]
    public int Results { get; init; }

    /// <summary>Rejected items; not every endpoint sends it.</summary>
    [JsonPropertyName("failed")]
    public int Failed { get; init; }
}
