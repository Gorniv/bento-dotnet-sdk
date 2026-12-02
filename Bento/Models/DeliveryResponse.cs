using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// Delivery Report answer (<c>GET /v1/delivery/report</c>): <c>{ "data", "meta", "error" }</c>. The docs do not describe the
/// report fields, so <see cref="Data"/> and <see cref="Meta"/> are kept as raw JSON.
/// See <see href="https://bentonow.com/docs/delivery_api#delivery-report" />.
/// </summary>
public record DeliveryReportResponse
{
    /// <summary>Report payload for the requested window; null when Bento could not load it.</summary>
    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }

    /// <summary>Metadata of the report; null when Bento sends none.</summary>
    [JsonPropertyName("meta")]
    public JsonElement? Meta { get; init; }

    /// <summary>Why the delivery data could not be loaded; null on success.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; init; }
}

/// <summary>
/// Recipient Events answer (<c>GET /v1/delivery/events</c>): <c>{ "events", "meta", "error" }</c>. The docs do not describe
/// the event fields, so each event is kept as raw JSON.
/// See <see href="https://bentonow.com/docs/delivery_api#recipient-events" />.
/// </summary>
public record DeliveryEventsResponse
{
    /// <summary>Delivery events of the recipient (at most the requested limit); null when Bento could not load them.</summary>
    [JsonPropertyName("events")]
    public List<JsonElement>? Events { get; init; }

    /// <summary>Metadata of the search; null when Bento sends none.</summary>
    [JsonPropertyName("meta")]
    public JsonElement? Meta { get; init; }

    /// <summary>Why the delivery events could not be loaded; null on success.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; init; }
}
