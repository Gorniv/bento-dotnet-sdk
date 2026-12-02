using System.Net;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class SubscriberServiceTests
{
    private const string Subscriber = """
        {"data":{"id":"42","type":"visitors","attributes":{"uuid":"u-1","email":"a@b.com","fields":{"plan":"pro"},
        "cached_tag_ids":[7,"8"],"tags":["lead"],"unsubscribed_at":null,"unsubscribed_reason":null,
        "attribution":{"first_page":"/"},"navigation_url":"https://app.bentonow.com/x"}}}
        """;

    [Fact]
    public async Task Find_unwraps_the_data_envelope_and_reads_numeric_tag_ids()
    {
        var bento = new FakeBento().Returns(Subscriber);

        var found = await new BentoSubscriberService(bento.Client()).FindSubscriberAsync("a@b.com");

        Assert.Equal("fetch/subscribers?email=a%40b.com&site_uuid=site-1", bento.Last.Path);
        Assert.Equal("42", found!.Id);
        Assert.Equal("u-1", found.Attributes!.Uuid);
        Assert.Equal(new[] { "7", "8" }, found.Attributes.CachedTagIds);
        Assert.Equal(new[] { "lead" }, found.Attributes.Tags);
        Assert.NotNull(found.Attributes.Attribution);
    }

    [Theory]
    [InlineData("{}", HttpStatusCode.OK)]
    [InlineData("""{"data":null}""", HttpStatusCode.OK)]
    [InlineData("""{"error":"not found"}""", HttpStatusCode.NotFound)]
    public async Task Find_returns_null_when_bento_does_not_know_the_address(string body, HttpStatusCode status)
    {
        var bento = new FakeBento().Returns(body, status);

        Assert.Null(await new BentoSubscriberService(bento.Client()).FindSubscriberAsync("a@b.com"));
    }

    [Fact]
    public async Task Find_by_uuid_alone_works()
    {
        var bento = new FakeBento().Returns(Subscriber);

        await new BentoSubscriberService(bento.Client()).FindSubscriberAsync(new FindSubscriberRequest { Uuid = "u-1" });

        Assert.Equal("fetch/subscribers?uuid=u-1&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Find_failure_throws_with_the_status()
    {
        var bento = new FakeBento().Returns("boom", HttpStatusCode.InternalServerError);

        var error = await Assert.ThrowsAsync<BentoException>(() => new BentoSubscriberService(bento.Client(o => o.MaxRetries = 0)).FindSubscriberAsync("a@b.com"));

        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
        Assert.Contains("boom", error.Message);
    }

    [Fact]
    public async Task Create_flattens_fields_and_returns_the_subscriber()
    {
        var bento = new FakeBento().Returns(Subscriber, HttpStatusCode.Created);
        var request = new SubscriberRequest("a@b.com", "Ann", Tags: new[] { "lead", " vip " }, Fields: new() { ["plan"] = "pro" })
        {
            UtmSource = "youtube"
        };

        var created = await new BentoSubscriberService(bento.Client()).CreateSubscriberAsync(request);

        Assert.Equal("42", created.Id);
        var subscriber = bento.Last.Json.GetProperty("subscriber");
        Assert.Equal("a@b.com", subscriber.GetProperty("email").GetString());
        Assert.Equal("Ann", subscriber.GetProperty("first_name").GetString());
        Assert.Equal("lead,vip", subscriber.GetProperty("tags").GetString());
        Assert.Equal("pro", subscriber.GetProperty("plan").GetString());
        Assert.Equal("youtube", subscriber.GetProperty("utm_source").GetString());
        Assert.False(subscriber.TryGetProperty("fields", out _));
    }

    [Fact]
    public async Task Import_reads_results_and_failed()
    {
        var bento = new FakeBento().Returns("""{"results":2,"failed":1}""");

        var result = await new BentoSubscriberService(bento.Client()).ImportSubscribersAsync(new[]
        {
            new SubscriberRequest("a@b.com") { CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), LifetimeValueAmount = 990 },
            new SubscriberRequest("c@d.com")
        });

        Assert.Equal(2, result.Results);
        Assert.Equal(1, result.Failed);
        Assert.Equal("batch/subscribers?site_uuid=site-1", bento.Last.Path);
        var first = bento.Last.Json.GetProperty("subscribers")[0];
        Assert.Equal(990, first.GetProperty("lifetime_value_amount").GetInt64());
        Assert.StartsWith("2026-01-01T00:00:00", first.GetProperty("created_at").GetString());
    }

    [Fact]
    public async Task Import_checks_the_batch_size()
    {
        var service = new BentoSubscriberService(new FakeBento().Client());

        await Assert.ThrowsAsync<ArgumentException>(() => service.ImportSubscribersAsync(Array.Empty<SubscriberRequest>()));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ImportSubscribersAsync(Enumerable.Range(0, 1001).Select(i => new SubscriberRequest($"u{i}@b.com"))));
    }

    [Fact]
    public async Task Search_is_a_get_with_tag_segment_and_date_filters()
    {
        var bento = new FakeBento().Returns("""{"data":[],"meta":{"page":2,"query":{}}}""");

        var page = await new BentoSubscriberService(bento.Client()).SearchSubscribersAsync(new SearchSubscribersRequest
        {
            Page = 2,
            Tags = new[] { "lead", "customer" },
            SegmentId = "s1",
            CreatedAt = new DateFilter { Gt = "2026-11-23T00:00:00Z" }
        });

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/search?page=2&tags=lead%2Ccustomer&segment_id=s1&created_at%5Bgt%5D=2026-11-23T00%3A00%3A00Z&site_uuid=site-1", bento.Last.Path);
        Assert.Equal(2, page.Meta!.Page);
    }

    [Fact]
    public async Task Activity_reads_the_summary_and_is_null_for_unknown_subscribers()
    {
        var bento = new FakeBento().Returns("""
            {"data":{"id":"u-1","type":"subscriber_activity","attributes":{"email":"a@b.com","uuid":"u-1",
            "summary":{"event_count":3,"last_event_at":"2026-11-30T10:00:00Z","last_email_opened_at":null,"last_email_clicked_at":null,
            "last_visit_at":null,"last_engagement":{"type":"$open","at":"2026-11-30T10:00:00Z"}},
            "recent_events":[{"uuid":"e1","type":"$open","happened_at":"2026-11-30T10:00:00Z","data":{}}]}}}
            """);
        var service = new BentoSubscriberService(bento.Client());

        var activity = await service.GetSubscriberActivityAsync("a@b.com", limit: 5);

        Assert.Equal("fetch/subscribers/activity?email=a%40b.com&limit=5&site_uuid=site-1", bento.Last.Path);
        Assert.Equal(3, activity!.Attributes!.Summary!.EventCount);
        Assert.Equal("$open", activity.Attributes.Summary.LastEngagement!.Type);
        Assert.Single(activity.Attributes.RecentEvents!);

        bento.Returns("""
            {"data":{"id":"u-2","type":"subscriber_activity","attributes":{"email":"c@b.com","uuid":"u-2",
            "summary":{"event_count":null,"last_event_at":null,"last_email_opened_at":"2026-01-05T08:00:00Z","last_email_clicked_at":null,
            "last_visit_at":null,"last_engagement":null},"recent_events":[]}}}
            """);
        var quiet = await service.GetSubscriberActivityAsync("c@b.com");
        Assert.Null(quiet!.Attributes!.Summary!.EventCount);
        Assert.Equal(new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), quiet.Attributes.Summary.LastEmailOpenedAt);

        bento.Returns("""{"error":"not a subscriber"}""", HttpStatusCode.NotFound);
        Assert.Null(await service.GetSubscriberActivityAsync("x@b.com"));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetSubscriberActivityAsync("a@b.com", limit: 101));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetSubscriberActivityAsync(null));
    }

    [Fact]
    public async Task Commands_return_how_many_were_queued()
    {
        var bento = new FakeBento().Returns("""{"results":2}""");

        var result = await new BentoCommandService(bento.Client()).ExecuteBatchCommandsAsync(new[]
        {
            CommandRequestHelper.AddTag("a@b.com", "lead"),
            CommandRequestHelper.AddField("a@b.com", "plan", "pro")
        });

        Assert.Equal(2, result.Results);
        Assert.Equal("fetch/commands?site_uuid=site-1", bento.Last.Path);
        var commands = bento.Last.Json.GetProperty("command");
        Assert.Equal("add_tag", commands[0].GetProperty("command").GetString());
        Assert.Equal("plan", commands[1].GetProperty("query").GetProperty("key").GetString());
    }

    [Fact]
    public async Task At_most_100_commands_go_in_one_request()
    {
        var commands = Enumerable.Range(0, 101).Select(i => CommandRequestHelper.Subscribe($"u{i}@b.com"));

        await Assert.ThrowsAsync<ArgumentException>(() => new BentoCommandService(new FakeBento().Client()).ExecuteBatchCommandsAsync(commands));
        await Assert.ThrowsAsync<ArgumentException>(() => new BentoSubscriberService(new FakeBento().Client()).RunCommandsAsync(commands));
    }
}
