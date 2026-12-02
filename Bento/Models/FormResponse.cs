using System.Text.Json;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>
/// One submission of a Bento form (<c>GET /v1/fetch/responses?id=…</c>, read as <c>BentoResource&lt;FormResponseAttributes&gt;</c>).
/// The endpoint is not in the API reference; the shape follows the types of the official Node SDK, and every part may be null.
/// </summary>
public record FormResponseAttributes
{
    /// <summary>Submission UUID.</summary>
    [JsonPropertyName("uuid")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Uuid { get; init; }

    /// <summary>The submitted data with the visitor's context.</summary>
    [JsonPropertyName("data")]
    public FormResponseData? Data { get; init; }
}

/// <summary>Data of one form submission (field names as in the official Node SDK; none are guaranteed).</summary>
public record FormResponseData
{
    /// <summary>Submission id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Submission (event) type.</summary>
    [JsonPropertyName("type")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Type { get; init; }

    /// <summary>When the form was submitted, as Bento sent it (kept as text because the format is not documented).</summary>
    [JsonPropertyName("date")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Date { get; init; }

    /// <summary>The submitted form fields (<c>{ "email": …, "first_name": … }</c>); null when absent.</summary>
    [JsonPropertyName("fields")]
    public JsonElement? Fields { get; init; }

    /// <summary>Extra submission details; null when absent.</summary>
    [JsonPropertyName("details")]
    public JsonElement? Details { get; init; }

    /// <summary>Who submitted the form.</summary>
    [JsonPropertyName("identity")]
    public FormResponseIdentity? Identity { get; init; }

    /// <summary>Visitor's IP address.</summary>
    [JsonPropertyName("ip")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Ip { get; init; }

    /// <summary>Site the form belongs to.</summary>
    [JsonPropertyName("site")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Site { get; init; }

    /// <summary>Visit id.</summary>
    [JsonPropertyName("visit")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Visit { get; init; }

    /// <summary>Visitor id.</summary>
    [JsonPropertyName("visitor")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Visitor { get; init; }

    /// <summary>Visitor's browser.</summary>
    [JsonPropertyName("browser")]
    public FormResponseBrowser? Browser { get; init; }

    /// <summary>Visitor's location by IP.</summary>
    [JsonPropertyName("location")]
    public FormResponseLocation? Location { get; init; }

    /// <summary>Page the form was submitted on.</summary>
    [JsonPropertyName("page")]
    public FormResponsePage? Page { get; init; }
}

/// <summary>Identity of the person who submitted a form.</summary>
public record FormResponseIdentity
{
    /// <summary>Email address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }
}

/// <summary>Browser of the visitor who submitted a form (sizes are kept as text, as the Node SDK types them).</summary>
public record FormResponseBrowser
{
    /// <summary>Window height.</summary>
    [JsonPropertyName("height")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Height { get; init; }

    /// <summary>Window width.</summary>
    [JsonPropertyName("width")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Width { get; init; }

    /// <summary>User-Agent header.</summary>
    [JsonPropertyName("user_agent")]
    public string? UserAgent { get; init; }
}

/// <summary>Location of the visitor who submitted a form, looked up by IP.</summary>
public record FormResponseLocation
{
    /// <summary>City.</summary>
    [JsonPropertyName("city_name")]
    public string? CityName { get; init; }

    /// <summary>Continent code, e.g. <c>EU</c>.</summary>
    [JsonPropertyName("continent_code")]
    public string? ContinentCode { get; init; }

    /// <summary>Two-letter country code.</summary>
    [JsonPropertyName("country_code2")]
    public string? CountryCode2 { get; init; }

    /// <summary>Three-letter country code.</summary>
    [JsonPropertyName("country_code3")]
    public string? CountryCode3 { get; init; }

    /// <summary>Country name.</summary>
    [JsonPropertyName("country_name")]
    public string? CountryName { get; init; }

    /// <summary>IP address the location was looked up for.</summary>
    [JsonPropertyName("ip")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Ip { get; init; }

    /// <summary>Latitude.</summary>
    [JsonPropertyName("latitude")]
    public double? Latitude { get; init; }

    /// <summary>Longitude.</summary>
    [JsonPropertyName("longitude")]
    public double? Longitude { get; init; }

    /// <summary>Postal code.</summary>
    [JsonPropertyName("postal_code")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? PostalCode { get; init; }

    /// <summary>Region name as looked up.</summary>
    [JsonPropertyName("real_region_name")]
    public string? RealRegionName { get; init; }

    /// <summary>Region code or name.</summary>
    [JsonPropertyName("region_name")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? RegionName { get; init; }

    /// <summary>The lookup request (usually the IP).</summary>
    [JsonPropertyName("request")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Request { get; init; }
}

/// <summary>Page a form was submitted on.</summary>
public record FormResponsePage
{
    /// <summary>Host name.</summary>
    [JsonPropertyName("host")]
    public string? Host { get; init; }

    /// <summary>Path.</summary>
    [JsonPropertyName("path")]
    public string? Path { get; init; }

    /// <summary>Protocol, e.g. <c>https:</c>.</summary>
    [JsonPropertyName("protocol")]
    public string? Protocol { get; init; }

    /// <summary>Referrer URL.</summary>
    [JsonPropertyName("referrer")]
    public string? Referrer { get; init; }

    /// <summary>Full URL.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }
}
