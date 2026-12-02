using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class DeliveryServiceTests
{
    // The docs show only the top-level shape ({ data, meta, error } and { events, meta, error }); the inner fields are made up.
    private const string ReportJson = """{"data":{"sent":120,"delivered":118,"bounced":2},"meta":{"start_date":"2026-07-01","end_date":"2026-07-08"}}""";
    private const string EventsJson = """{"events":[{"event":"delivered","timestamp":"2026-07-02T10:00:00Z"},{"event":"opened"}],"meta":{"count":2}}""";

    private static (FakeBento Bento, BentoDeliveryService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoDeliveryService(bento.Client(o => o.MaxRetries = 0)));
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoDeliveryService(null!));
    }

    [Fact]
    public async Task Report_without_dates_uses_bentos_default_window()
    {
        var (bento, service) = Create(ReportJson);

        var report = await service.GetReportAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("delivery/report?site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);
        Assert.Equal(118, report.Data!.Value.GetProperty("delivered").GetInt32());
        Assert.Equal("2026-07-01", report.Meta!.Value.GetProperty("start_date").GetString());
        Assert.Null(report.Error);
    }

    [Fact]
    public async Task Report_dates_are_sent_as_utc_iso_8601()
    {
        var (bento, service) = Create(ReportJson);

        var response = await service.GetReportAsync<JsonElement>(
            new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 8, 3, 0, 0, TimeSpan.FromHours(3)));

        Assert.True(response.Success);
        Assert.Equal("delivery/report?start_date=2026-07-01T00%3A00%3A00Z&end_date=2026-07-08T00%3A00%3A00Z&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Events_send_email_window_and_limit()
    {
        var (bento, service) = Create(EventsJson);

        var events = await service.GetEventsAsync("person@example.com",
            new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 7, 8, 0, 0, 0, TimeSpan.Zero), 50);

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal(
            "delivery/events?email=person%40example.com&start_date=2026-07-01T00%3A00%3A00Z&end_date=2026-07-08T00%3A00%3A00Z&limit=50&site_uuid=site-1",
            bento.Last.Path);
        Assert.Equal(2, events.Events!.Count);
        Assert.Equal("delivered", events.Events[0].GetProperty("event").GetString());
        Assert.Equal(2, events.Meta!.Value.GetProperty("count").GetInt32());
        Assert.Null(events.Error);
    }

    [Fact]
    public async Task Events_with_only_an_email_send_only_the_email()
    {
        var (bento, service) = Create(EventsJson);

        await service.GetEventsAsync<JsonElement>("i+test@example.com");

        Assert.Equal("delivery/events?email=i%2Btest%40example.com&site_uuid=site-1", bento.Last.Path);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Events_limit_of_1_to_100_is_sent(int limit)
    {
        var (bento, service) = Create(EventsJson);

        await service.GetEventsAsync("a@b.com", limit: limit);

        Assert.EndsWith($"&limit={limit}&site_uuid=site-1", bento.Last.Path);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-5)]
    public async Task Events_limit_outside_1_to_100_is_rejected(int limit)
    {
        var (bento, service) = Create();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetEventsAsync("a@b.com", limit: limit));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Events_need_an_email()
    {
        var (bento, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetEventsAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetEventsAsync(" "));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Start_after_end_is_rejected()
    {
        var (bento, service) = Create();
        var start = new DateTimeOffset(2026, 7, 8, 0, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetReportAsync(start, end));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetEventsAsync("a@b.com", start, end));
        Assert.Empty(bento.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Invalid date")]
    [InlineData(HttpStatusCode.Forbidden, "Transactional Platform is required.")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Delivery data is unavailable")]
    public async Task Typed_methods_throw_bento_exception_on_errors(HttpStatusCode status, string message)
    {
        var (_, service) = Create($$"""{"error":"{{message}}"}""", status);

        var report = await Assert.ThrowsAsync<BentoException>(() => service.GetReportAsync());
        var events = await Assert.ThrowsAsync<BentoException>(() => service.GetEventsAsync("a@b.com"));

        Assert.Equal(status, report.StatusCode);
        Assert.Contains(message, report.Message);
        Assert.Equal(status, events.StatusCode);
    }

    [Fact]
    public async Task Typed_methods_throw_when_a_2xx_body_carries_an_error()
    {
        var (_, service) = Create("""{"data":null,"events":null,"meta":{},"error":"Delivery data could not be loaded"}""");

        var report = await Assert.ThrowsAsync<BentoException>(() => service.GetReportAsync());
        var events = await Assert.ThrowsAsync<BentoException>(() => service.GetEventsAsync("a@b.com"));

        Assert.Contains("Delivery data could not be loaded", report.Message);
        Assert.Equal(HttpStatusCode.OK, events.StatusCode);
    }

    [Fact]
    public async Task Generic_methods_return_the_body_error_without_throwing()
    {
        var (_, service) = Create("""{"error":"Delivery data could not be loaded"}""");

        var response = await service.GetReportAsync<DeliveryReportResponse>();

        Assert.True(response.Success);
        Assert.Equal("Delivery data could not be loaded", response.Data!.Error);
    }
}
