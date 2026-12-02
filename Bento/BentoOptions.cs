using System;

namespace Bento;

/// <summary>
/// Settings of the Bento client, bound from the <c>Bento</c> configuration section.
/// See <see href="https://bentonow.com/docs/authentication" /> for the keys.
/// </summary>
public class BentoOptions
{
    public const string SectionName = "Bento";

    /// <summary>Default API root.</summary>
    public const string DefaultBaseUrl = "https://app.bentonow.com/api/v1/";

    /// <summary>Publishable key (user name of HTTP Basic auth).</summary>
    public string PublishableKey { get; set; } = string.Empty;

    /// <summary>Secret key (password of HTTP Basic auth). Never log it.</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Site UUID. The client adds it to every request as the <c>site_uuid</c> query parameter.</summary>
    public string SiteUuid { get; set; } = string.Empty;

    /// <summary>API root; change it only for tests or a proxy.</summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// <c>User-Agent</c> header. Bento requires one (Cloudflare blocks requests without it);
    /// by default <c>bento-dotnet-{SiteUuid}</c>, like the other official SDKs.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>HTTP timeout per attempt. <c>null</c> keeps the <see cref="System.Net.Http.HttpClient"/> default (100 seconds).</summary>
    public TimeSpan? Timeout { get; set; }

    /// <summary>
    /// How many times a request is repeated after HTTP 429 (any method) or 503 (GET only).
    /// The wait is the <c>Retry-After</c> header, or 1, 2, 4… seconds without it. 0 turns retries off.
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Longest wait before a retry. When Bento asks to wait longer (hourly limits), the client returns the 429 response
    /// right away with <see cref="BentoResponse{T}.RetryAfter"/> set instead of blocking.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromSeconds(30);
}
