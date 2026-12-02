using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>
/// An event for Create Events (<c>batch/events</c>). Events create the subscriber when it does not exist and trigger automations.
/// See <see href="https://bentonow.com/docs/events_api" />.
/// </summary>
/// <param name="Type">Event name (required), e.g. <c>$purchase</c>.</param>
/// <param name="Email">Email of the subscriber (required).</param>
/// <param name="Fields">Flat key/value pairs written to the subscriber's fields; must not be nested.</param>
/// <param name="Details">Event metadata; may be nested. A <c>value</c> entry needs <c>amount</c> and <c>currency</c>.</param>
/// <param name="Date">When the event happened; Bento uses the time it received the request when omitted.</param>
public record EventRequest(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("fields")] Dictionary<string, object>? Fields = null,
    [property: JsonPropertyName("details")] Dictionary<string, object>? Details = null,
    [property: JsonPropertyName("date")] DateTimeOffset? Date = null
);

/// <summary>Request body of Create Events: <c>{ "events": [ … ] }</c>.</summary>
public record CreateEventsRequest(
    [property: JsonPropertyName("events")] IEnumerable<EventRequest> Events
);
