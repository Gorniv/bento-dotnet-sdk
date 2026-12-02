using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Bento.Tests;

/// <summary>A request the fake handler received.</summary>
public sealed record SentRequest(HttpMethod Method, string Url, string? Body)
{
    /// <summary>Path and query after <c>/api/v1/</c>, e.g. <c>fetch/tags?site_uuid=site-1</c>.</summary>
    public string Path => Url.Substring(Url.IndexOf("/api/v1/", StringComparison.Ordinal) + "/api/v1/".Length);

    public JsonElement Json => JsonDocument.Parse(Body ?? "null").RootElement;
}

/// <summary>
/// Real <see cref="BentoClient"/> over a fake HTTP handler: records every request and answers with queued responses
/// (the last one repeats). Nothing goes to Bento.
/// </summary>
public sealed class FakeBento : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();
    private Func<HttpResponseMessage> _last = () => Json(HttpStatusCode.OK, "{}");

    public List<SentRequest> Requests { get; } = new();

    public SentRequest Last => Requests[^1];

    public BentoClient Client(Action<BentoOptions>? configure = null)
    {
        var options = new BentoOptions { PublishableKey = "pub", SecretKey = "secret", SiteUuid = "site-1" };
        configure?.Invoke(options);
        return new BentoClient(new HttpClient(this), Options.Create(options), NullLogger<BentoClient>.Instance);
    }

    public FakeBento Returns(string json, HttpStatusCode status = HttpStatusCode.OK) => Returns(() => Json(status, json));

    public FakeBento Returns(Func<HttpResponseMessage> response)
    {
        _responses.Enqueue(response);
        return this;
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add(new SentRequest(request.Method, request.RequestUri!.AbsoluteUri, body));
        if (_responses.Count > 0)
        {
            _last = _responses.Dequeue();
        }

        return _last();
    }
}
