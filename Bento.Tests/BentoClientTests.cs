using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace Bento.Tests;

public sealed class BentoClientTests
{
    [Fact]
    public async Task Query_values_are_escaped_once_and_site_uuid_is_added()
    {
        var bento = new FakeBento();

        await bento.Client().GetAsync<JsonElement>("fetch/subscribers", new { email = "i+test@example.com" });

        Assert.Equal("fetch/subscribers?email=i%2Btest%40example.com&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Query_values_are_culture_invariant()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("ru-RU");
        try
        {
            var bento = new FakeBento();

            await bento.Client().GetAsync<JsonElement>("x", new
            {
                amount = 1.5,
                flag = true,
                when = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero),
                tags = new[] { "a", "b" },
                skipped = (string?)null
            });

            Assert.Equal("x?amount=1.5&flag=true&when=2026-12-02T10%3A00%3A00.0000000%2B00%3A00&tags=a%2Cb&site_uuid=site-1", bento.Last.Path);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private sealed class Query
    {
        [JsonPropertyName("email")] public string Email { get; set; } = "";
        [JsonPropertyName("site_uuid")] public string SiteUuid { get; set; } = "";
    }

    [Fact]
    public async Task Query_classes_use_json_names_and_their_own_site_uuid()
    {
        var bento = new FakeBento();

        await bento.Client().GetAsync<JsonElement>("fetch/subscribers", new Query { Email = "a@b.com", SiteUuid = "other" });

        Assert.Equal("fetch/subscribers?email=a%40b.com&site_uuid=other", bento.Last.Path);
    }

    [Fact]
    public async Task Dictionary_query_keeps_bracket_names()
    {
        var bento = new FakeBento();

        await bento.Client().GetAsync<JsonElement>("fetch/exports", new Dictionary<string, object?> { ["created_at[gt]"] = "2026-11-23" });

        Assert.Equal("fetch/exports?created_at%5Bgt%5D=2026-11-23&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Endpoint_with_its_own_query_continues_with_ampersand()
    {
        var bento = new FakeBento();

        await bento.Client().GetAsync<JsonElement>("experimental/blacklist?domain=example.com");

        Assert.Equal("experimental/blacklist?domain=example.com&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Object_bodies_carry_site_uuid_too()
    {
        var bento = new FakeBento();
        var client = bento.Client();

        await client.PostAsync<JsonElement>("batch/events", new { events = new[] { new { type = "$x" } } });
        Assert.Equal("site-1", bento.Last.Json.GetProperty("site_uuid").GetString());
        Assert.Equal("batch/events?site_uuid=site-1", bento.Last.Path);

        await client.PatchAsync<JsonElement>("fetch/segments/1", new Dictionary<string, object?> { ["site_uuid"] = "own", ["segment"] = null });
        Assert.Equal("own", bento.Last.Json.GetProperty("site_uuid").GetString());
        Assert.Equal(JsonValueKind.Null, bento.Last.Json.GetProperty("segment").ValueKind);
        Assert.Equal("PATCH", bento.Last.Method.Method);
    }

    [Fact]
    public async Task Headers_are_basic_auth_json_and_user_agent()
    {
        HttpRequestMessage? seen = null;
        var handler = new CapturingHandler(r => seen = r);
        var client = new BentoClient(new HttpClient(handler),
            Microsoft.Extensions.Options.Options.Create(new BentoOptions { PublishableKey = "pub", SecretKey = "secret", SiteUuid = "site-1" }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BentoClient>.Instance);

        await client.GetAsync<JsonElement>("fetch/tags");

        Assert.Equal("Basic", seen!.Headers.Authorization!.Scheme);
        Assert.Equal(Convert.ToBase64String("pub:secret"u8.ToArray()), seen.Headers.Authorization.Parameter);
        Assert.Equal("bento-dotnet-site-1", seen.Headers.UserAgent.ToString());
        Assert.Contains(seen.Headers.Accept, a => a.MediaType == "application/json");
    }

    private sealed class CapturingHandler(Action<HttpRequestMessage> seen) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            seen(request);
            return Task.FromResult(FakeBento.Json(HttpStatusCode.OK, "{}"));
        }
    }

    [Fact]
    public async Task Empty_2xx_body_is_a_success_without_data()
    {
        var bento = new FakeBento().Returns("", HttpStatusCode.Accepted);

        var response = await bento.Client().PostAsync<JsonElement>("data_deletion_requests", new { });

        Assert.True(response.Success);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(JsonValueKind.Undefined, response.Data.ValueKind);
    }

    [Fact]
    public async Task Unreadable_2xx_body_is_a_failure_not_an_exception()
    {
        var bento = new FakeBento().Returns("<html>blocked</html>");

        var response = await bento.Client().GetAsync<JsonElement>("fetch/tags");

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("<html>blocked</html>", response.RawContent);
        Assert.Contains("could not be read", response.Error);
    }

    [Fact]
    public async Task Rate_limited_requests_are_retried_after_the_retry_after_delay()
    {
        var bento = new FakeBento()
            .Returns(() => RateLimited(TimeSpan.Zero))
            .Returns("""{"results":1}""");

        var response = await bento.Client().PostAsync<JsonElement>("batch/emails", new { emails = Array.Empty<object>() });

        Assert.True(response.Success);
        Assert.Equal(2, bento.Requests.Count);
    }

    [Fact]
    public async Task Long_retry_after_is_returned_instead_of_waited_for()
    {
        var bento = new FakeBento().Returns(() => RateLimited(TimeSpan.FromHours(1)));

        var response = await bento.Client().GetAsync<JsonElement>("stats/site");

        Assert.False(response.Success);
        Assert.Equal((HttpStatusCode)429, response.StatusCode);
        Assert.Equal(TimeSpan.FromHours(1), response.RetryAfter);
        Assert.Single(bento.Requests);
    }

    [Fact]
    public async Task Retries_stop_after_max_retries_and_503_is_retried_only_for_get()
    {
        var bento = new FakeBento().Returns(() => RateLimited(TimeSpan.Zero));
        await bento.Client(o => o.MaxRetries = 1).GetAsync<JsonElement>("fetch/tags");
        Assert.Equal(2, bento.Requests.Count);

        var unavailable = new FakeBento().Returns("{}", HttpStatusCode.ServiceUnavailable);
        await unavailable.Client(o => o.MaxRetries = 1).PostAsync<JsonElement>("batch/events", new { });
        Assert.Single(unavailable.Requests);
    }

    private static HttpResponseMessage RateLimited(TimeSpan wait)
    {
        var response = FakeBento.Json((HttpStatusCode)429, """{"error":"rate_limit_exceeded"}""");
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(wait);
        return response;
    }

    [Fact]
    public async Task Cancellation_reaches_the_request()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new FakeBento().Client().GetAsync<JsonElement>("fetch/tags", null, cancel.Token));
    }
}
