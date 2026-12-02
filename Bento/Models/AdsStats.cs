using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Attribution dimensions of Get Ads Stats.</summary>
public static class AdsStatsDimensions
{
    public const string Source = "source";
    public const string Campaign = "campaign";
    public const string Medium = "medium";
    public const string Content = "content";
    public const string Ad = "ad";
}

/// <summary>
/// Filters of Get Ads Stats (<c>GET stats/ads</c>): signups, customers and revenue by attribution.
/// See <see href="https://bentonow.com/docs/stats#get-ads-stats" />.
/// </summary>
public record AdsStatsRequest
{
    /// <summary>One of <see cref="AdsStatsDimensions"/>; Bento's default is <c>source</c>.</summary>
    public string? Dimension { get; init; }

    /// <summary>An exact dimension value, e.g. <c>youtube</c>; empty returns the top values.</summary>
    public string? Value { get; init; }

    /// <summary>Start of the window; natural language works (<c>last week</c>, <c>3 days ago</c>).</summary>
    public string? StartDate { get; init; }

    /// <summary>End of the window; Bento's default is now.</summary>
    public string? EndDate { get; init; }

    /// <summary><c>all_revenue</c> (default), <c>first_revenue</c> or <c>subscriptions</c>.</summary>
    public string? RevenueMode { get; init; }
}

/// <summary>Answer of Get Ads Stats. Money is in cents. Parts the docs describe loosely stay <see cref="JsonElement"/>.</summary>
public record AdsStatsResponse
{
    [JsonPropertyName("dimension")]
    public string? Dimension { get; init; }

    [JsonPropertyName("dimensionLabel")]
    public string? DimensionLabel { get; init; }

    /// <summary>Attribution settings: mode, window days and so on.</summary>
    [JsonPropertyName("attribution")]
    public JsonElement? Attribution { get; init; }

    [JsonPropertyName("revenueMode")]
    public JsonElement? RevenueMode { get; init; }

    [JsonPropertyName("totals")]
    public AdsStatsTotals? Totals { get; init; }

    /// <summary>Time series (the docs' example calls it <c>chartData</c>).</summary>
    [JsonPropertyName("chartData")]
    public JsonElement? ChartData { get; init; }

    /// <summary>Time series under the name the docs' text uses.</summary>
    [JsonPropertyName("chart")]
    public JsonElement? Chart { get; init; }

    /// <summary>Ranked rows of the dimension.</summary>
    [JsonPropertyName("breakdown")]
    public List<AdsStatsRow>? Breakdown { get; init; }

    [JsonPropertyName("revenueTruncated")]
    public bool? RevenueTruncated { get; init; }
}

public record AdsStatsTotals
{
    [JsonPropertyName("signups")]
    public double? Signups { get; init; }

    [JsonPropertyName("customers")]
    public double? Customers { get; init; }

    [JsonPropertyName("revenueCents")]
    public double? RevenueCents { get; init; }

    [JsonPropertyName("revenueCurrency")]
    public string? RevenueCurrency { get; init; }

    [JsonPropertyName("revenueByCurrency")]
    public JsonElement? RevenueByCurrency { get; init; }

    [JsonPropertyName("revenueVisitorCount")]
    public double? RevenueVisitorCount { get; init; }

    [JsonPropertyName("customerRate")]
    public double? CustomerRate { get; init; }

    [JsonPropertyName("topSource")]
    public JsonElement? TopSource { get; init; }
}

public record AdsStatsRow
{
    /// <summary>Dimension value, e.g. <c>youtube</c>.</summary>
    [JsonPropertyName("key")]
    public string? Key { get; init; }

    [JsonPropertyName("signups")]
    public double? Signups { get; init; }

    [JsonPropertyName("customers")]
    public double? Customers { get; init; }

    [JsonPropertyName("customerRate")]
    public double? CustomerRate { get; init; }

    [JsonPropertyName("revenueCents")]
    public double? RevenueCents { get; init; }

    [JsonPropertyName("revenueCurrency")]
    public string? RevenueCurrency { get; init; }

    [JsonPropertyName("revenueByCurrency")]
    public JsonElement? RevenueByCurrency { get; init; }

    [JsonPropertyName("revenuePerSignupCents")]
    public double? RevenuePerSignupCents { get; init; }
}
