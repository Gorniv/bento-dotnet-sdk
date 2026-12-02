using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Bento;

/// <inheritdoc />
public class BentoClient : IBentoClient
{
    private static readonly HttpMethod Patch = new("PATCH");

    private readonly HttpClient _httpClient;
    private readonly BentoOptions _options;
    private readonly ILogger<BentoClient> _logger;

    public BentoClient(HttpClient httpClient, IOptions<BentoOptions> options, ILogger<BentoClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var baseUrl = string.IsNullOrWhiteSpace(_options.BaseUrl) ? BentoOptions.DefaultBaseUrl : _options.BaseUrl;
        _httpClient.BaseAddress = new Uri(baseUrl.EndsWith("/") ? baseUrl : baseUrl + "/");
        if (_options.Timeout.HasValue)
        {
            _httpClient.Timeout = _options.Timeout.Value;
        }

        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_options.PublishableKey}:{_options.SecretKey}"));
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            string.IsNullOrWhiteSpace(_options.UserAgent) ? $"bento-dotnet-{_options.SiteUuid}" : _options.UserAgent);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetAsync<T>(string endpoint, object? queryParams = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, endpoint, queryParams, null, cancellationToken);

    /// <inheritdoc />
    public Task<BentoResponse<T>> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, endpoint, null, data, cancellationToken);

    /// <inheritdoc />
    public Task<BentoResponse<T>> PatchAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(Patch, endpoint, null, data, cancellationToken);

    /// <inheritdoc />
    public Task<BentoResponse<T>> DeleteAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Delete, endpoint, null, data, cancellationToken);

    private async Task<BentoResponse<T>> SendAsync<T>(HttpMethod method, string endpoint, object? queryParams, object? data, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(endpoint)) throw new ArgumentException("Endpoint is required", nameof(endpoint));

        var url = BuildUrl(endpoint, queryParams);
        var body = data == null ? null : SerializeBody(data);
        _logger.LogDebug("Bento {Method} {Path}", method, endpoint.Split('?')[0]);
        _logger.LogTrace("Bento request {Method} {Url} {Body}", method, url, body);

        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, url);
            if (body != null)
            {
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }

            using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var delay = RetryDelay(method, response, attempt);
            if (delay.HasValue)
            {
                _logger.LogWarning("Bento answered {StatusCode} to {Method} {Path}; retrying in {Delay}", (int)response.StatusCode, method,
                    endpoint.Split('?')[0], delay.Value);
                await Task.Delay(delay.Value, cancellationToken).ConfigureAwait(false);
                continue;
            }

            return await ProcessResponseAsync<T>(response).ConfigureAwait(false);
        }
    }

    private TimeSpan? RetryDelay(HttpMethod method, HttpResponseMessage response, int attempt)
    {
        var retriable = response.StatusCode == (HttpStatusCode)429 ||
                        (response.StatusCode == HttpStatusCode.ServiceUnavailable && method == HttpMethod.Get);
        if (!retriable || attempt >= _options.MaxRetries)
        {
            return null;
        }

        var delay = RetryAfter(response) ?? TimeSpan.FromSeconds(Math.Pow(2, attempt));
        return delay <= _options.MaxRetryDelay ? delay : null;
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        if (header?.Delta != null) return header.Delta.Value;
        if (header?.Date != null)
        {
            var wait = header.Date.Value - DateTimeOffset.UtcNow;
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }

    /// <summary>
    /// JSON body; an object body also gets <c>site_uuid</c> unless it has one. Bento reads it from the query on most
    /// endpoints, but render, test send, broadcast and segment updates, workflow proposals and uploads read it from the body.
    /// </summary>
    private string SerializeBody(object data)
    {
        var node = JsonSerializer.SerializeToNode(data, data.GetType(), BentoJson.Options);
        if (node is JsonObject json && !json.ContainsKey("site_uuid") && !string.IsNullOrEmpty(_options.SiteUuid))
        {
            json["site_uuid"] = _options.SiteUuid;
        }

        return node?.ToJsonString(BentoJson.Options) ?? "null";
    }

    private string BuildUrl(string endpoint, object? queryParams)
    {
        var pairs = ObjectExtensions.ToQueryPairs(queryParams);
        var hasSiteUuid = pairs.Any(p => p.Key == "site_uuid") || endpoint.Contains("site_uuid=");
        if (!hasSiteUuid)
        {
            pairs.Add(new KeyValuePair<string, string>("site_uuid", _options.SiteUuid));
        }

        if (pairs.Count == 0)
        {
            return endpoint;
        }

        // An endpoint may arrive with its own (already escaped) query string: continue it with '&'.
        var separator = endpoint.Contains("?") ? "&" : "?";
        return endpoint + separator + string.Join("&", pairs.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));
    }

    private async Task<BentoResponse<T>> ProcessResponseAsync<T>(HttpResponseMessage response)
    {
        var content = response.Content == null ? string.Empty : await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        var retryAfter = RetryAfter(response);
        _logger.LogTrace("Bento response {StatusCode} {Content}", (int)response.StatusCode, content);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Bento request failed with status {StatusCode}: {Error}", (int)response.StatusCode, Short(content));
            return new BentoResponse<T>
            {
                Success = false,
                Error = content,
                StatusCode = response.StatusCode,
                RawContent = content,
                RetryAfter = retryAfter
            };
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return new BentoResponse<T> { Success = true, StatusCode = response.StatusCode, RawContent = content };
        }

        try
        {
            return new BentoResponse<T>
            {
                Success = true,
                Data = JsonSerializer.Deserialize<T>(content, BentoJson.Options),
                StatusCode = response.StatusCode,
                RawContent = content
            };
        }
        catch (JsonException ex)
        {
            // 2xx with HTML (a Cloudflare page) or a shape the model does not match: report it instead of throwing.
            _logger.LogWarning(ex, "Bento answered {StatusCode} with a body that is not {Type}", (int)response.StatusCode, typeof(T).Name);
            return new BentoResponse<T>
            {
                Success = false,
                Error = $"Bento answered HTTP {(int)response.StatusCode} with a body that could not be read as {typeof(T).Name}: {ex.Message}",
                StatusCode = response.StatusCode,
                RawContent = content
            };
        }
    }

    private static string Short(string value) => value.Length > 500 ? value.Substring(0, 500) : value;
}
