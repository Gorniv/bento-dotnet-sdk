using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// A subscriber for Create Subscriber and Import Subscribers. In the request every custom field is written at the top level of
/// the item (there is no <c>fields</c> wrapper), next to the documented keys.
/// See <see href="https://bentonow.com/docs/subscribers" />.
/// </summary>
/// <param name="Email">Email address (required).</param>
/// <param name="FirstName">First name.</param>
/// <param name="LastName">Last name.</param>
/// <param name="Tags">Tags to add; unknown tags are created. Sent as a comma-separated string.</param>
/// <param name="RemoveTags">Tags to remove. Sent as a comma-separated string.</param>
/// <param name="Fields">Custom fields; each key becomes a top-level key of the item.</param>
public record SubscriberRequest(
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("first_name")] string? FirstName = null,
    [property: JsonPropertyName("last_name")] string? LastName = null,
    [property: JsonPropertyName("tags"), JsonConverter(typeof(StringArrayToCommaSeparatedConverter))] IEnumerable<string>? Tags = null,
    [property: JsonPropertyName("remove_tags"), JsonConverter(typeof(StringArrayToCommaSeparatedConverter))] IEnumerable<string>? RemoveTags = null,
    [property: JsonPropertyName("fields")] Dictionary<string, object>? Fields = null
)
{
    /// <summary>Backfills the creation date (Import Subscribers).</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>Lifetime value in cents (Import Subscribers); send it with <see cref="LifetimeValueCurrency"/>.</summary>
    [JsonPropertyName("lifetime_value_amount")]
    public long? LifetimeValueAmount { get; init; }

    /// <summary>Three-letter currency code of <see cref="LifetimeValueAmount"/>.</summary>
    [JsonPropertyName("lifetime_value_currency")]
    public string? LifetimeValueCurrency { get; init; }

    [JsonPropertyName("utm_source")]
    public string? UtmSource { get; init; }

    [JsonPropertyName("utm_medium")]
    public string? UtmMedium { get; init; }

    [JsonPropertyName("utm_campaign")]
    public string? UtmCampaign { get; init; }

    [JsonPropertyName("utm_content")]
    public string? UtmContent { get; init; }

    [JsonPropertyName("utm_term")]
    public string? UtmTerm { get; init; }
}
