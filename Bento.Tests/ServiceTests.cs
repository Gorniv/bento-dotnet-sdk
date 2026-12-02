using System.Net;
using System.Text.Json;
using Bento.Extensions;
using Bento.Models;
using Bento.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bento.Tests;

public sealed class EventAndEmailServiceTests
{
    [Fact]
    public async Task Events_carry_their_date_and_report_rejections()
    {
        var bento = new FakeBento().Returns("""{"results":1,"failed":1,"errors":[{"index":1,"error":"invalid email"}]}""");

        var result = await new BentoEventService(bento.Client()).TrackEventsAsync(new[]
        {
            new EventRequest("$purchase", "a@b.com", Date: new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)),
            new EventRequest("$purchase", "bad")
        });

        Assert.Equal(1, result.Failed);
        Assert.Equal("invalid email", Assert.Single(result.Errors!).Error);
        Assert.StartsWith("2026-12-01T08:00:00", bento.Last.Json.GetProperty("events")[0].GetProperty("date").GetString());
        Assert.False(bento.Last.Json.GetProperty("events")[1].TryGetProperty("date", out _));
    }

    [Fact]
    public async Task Event_failure_keeps_the_status_and_batches_are_limited()
    {
        var bento = new FakeBento().Returns("""{"error":"bad"}""", HttpStatusCode.UnprocessableEntity);
        var service = new BentoEventService(bento.Client());

        var error = await Assert.ThrowsAsync<BentoException>(() => service.TrackEventAsync(new EventRequest("$x", "a@b.com")));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.TrackEventsAsync(Enumerable.Range(0, 1001).Select(i => new EventRequest("$x", $"u{i}@b.com"))));
    }

    [Fact]
    public async Task Email_failure_throws_instead_of_reporting_zero()
    {
        var bento = new FakeBento().Returns("boom", HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<BentoException>(() =>
            new BentoEmailService(bento.Client()).SendEmailAsync(new EmailRequest("a@b.com", "f@b.com", "s", "<p>x</p>")));
    }

    [Fact]
    public async Task At_most_60_emails_go_in_one_request()
    {
        var bento = new FakeBento().Returns("""{"results":60}""");
        var service = new BentoEmailService(bento.Client());
        EmailRequest Email(int i) => new($"u{i}@b.com", "f@b.com", "s", "<p>x</p>", Transactional: true);

        Assert.Equal(60, (await service.SendBatchEmailsAsync(Enumerable.Range(0, 60).Select(Email))).Results);
        Assert.True(bento.Last.Json.GetProperty("emails")[0].GetProperty("transactional").GetBoolean());
        await Assert.ThrowsAsync<ArgumentException>(() => service.SendBatchEmailsAsync(Enumerable.Range(0, 61).Select(Email)));
    }
}

public sealed class TagAndFieldServiceTests
{
    [Fact]
    public async Task Tags_are_read_without_dynamic()
    {
        var bento = new FakeBento().Returns("""
            {"data":[{"id":7,"type":"tags","attributes":{"name":"lead","created_at":"2024-01-01T00:00:00Z","discarded_at":null,"site_id":3}}]}
            """);

        var tag = Assert.Single(await new BentoTagService(bento.Client()).GetTagsAsync());

        Assert.Equal("7", tag.Id);
        Assert.Equal("lead", tag.Attributes!.Name);
        Assert.Equal("3", tag.Attributes.SiteId);
    }

    [Fact]
    public async Task Created_tag_and_field_are_unwrapped()
    {
        var bento = new FakeBento()
            .Returns("""{"data":{"id":"9","type":"tags","attributes":{"name":"vip"}}}""", HttpStatusCode.Created)
            .Returns("""{"data":{"id":"5","type":"visitors-fields","attributes":{"name":"Plan","key":"plan","whitelisted":null}}}""", HttpStatusCode.Created);

        var tag = await new BentoTagService(bento.Client()).CreateTagAsync(new TagRequest("vip"));
        Assert.Equal("vip", bento.Last.Json.GetProperty("tag").GetProperty("name").GetString());
        Assert.Equal("9", tag.Id);

        var field = await new BentoFieldService(bento.Client()).CreateFieldAsync(new FieldRequest("plan"));
        Assert.Equal("plan", field.Attributes!.Key);
    }

    [Fact]
    public async Task Delete_tag_sends_the_name_in_the_body()
    {
        var bento = new FakeBento().Returns("""{"message":"Tag (vip) deleted successfully"}""");

        var result = await new BentoTagService(bento.Client()).DeleteTagAsync("9", "vip");

        Assert.Equal(HttpMethod.Delete, bento.Last.Method);
        Assert.Equal("fetch/tags/9?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("vip", bento.Last.Json.GetProperty("tag").GetProperty("name").GetString());
        Assert.Contains("deleted", result.Message);
    }
}

public sealed class BroadcastServiceTests
{
    private const string Detail = """
        {"data":{"id":"77","type":"broadcast","attributes":{"name":"Nov","status":"draft","subject":"Hi","preview_text":null,"html":"<p>x</p>",
        "template_id":12,"author":{"id":3,"name":"News","email":"news@b.com"},
        "audience":{"segment_ids":[5],"inclusive_tags":["lead"],"exclusive_tags":[],"visitor_query":null},
        "send_at":null,"approved_at":null,"batch_size_per_hour":1000,"created_at":"2026-11-01T00:00:00Z","sent_final_batch_at":null,
        "share_url":"https://x","stats":{}}}}
        """;

    [Fact]
    public async Task List_sends_status_and_one_site_uuid()
    {
        var bento = new FakeBento().Returns("""{"data":[{"id":1,"type":"broadcasts","attributes":{"name":"a","template":{"template_id":4}}}]}""");

        var list = await new BentoBroadcastService(bento.Client()).GetBroadcastsAsync(2, "other-site", BroadcastStatuses.Draft);

        Assert.Equal("fetch/broadcasts?page=2&status=draft&site_uuid=other-site", bento.Last.Path);
        Assert.Equal("1", list.Data[0].Id);
        Assert.Equal("4", list.Data[0].Attributes.Template.TemplateId);
    }

    [Fact]
    public async Task Get_returns_the_detail_or_null()
    {
        var bento = new FakeBento().Returns(Detail);
        var service = new BentoBroadcastService(bento.Client());

        var broadcast = await service.GetBroadcastAsync("broadcast_abc");

        Assert.Equal("fetch/broadcasts/broadcast_abc?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("draft", broadcast!.Attributes!.Status);
        Assert.Equal("3", broadcast.Attributes.Author!.Id);
        Assert.Equal(new[] { "5" }, broadcast.Attributes.Audience!.SegmentIds);

        bento.Returns("""{"error":"not found"}""", HttpStatusCode.NotFound);
        Assert.Null(await service.GetBroadcastAsync("1"));
    }

    [Fact]
    public async Task Update_sends_only_set_fields_and_can_unlink_the_segment()
    {
        var bento = new FakeBento().Returns(Detail);

        await new BentoBroadcastService(bento.Client()).UpdateBroadcastAsync("77", new BroadcastUpdate
        {
            Subject = "New",
            RemoveSegment = true,
            InclusiveTags = Array.Empty<string>(),
            Approved = false
        });

        Assert.Equal("PATCH", bento.Last.Method.Method);
        Assert.Equal("fetch/broadcasts/77?site_uuid=site-1", bento.Last.Path);
        var body = bento.Last.Json;
        Assert.Equal("site-1", body.GetProperty("site_uuid").GetString());
        var broadcast = body.GetProperty("broadcast");
        Assert.Equal("New", broadcast.GetProperty("subject").GetString());
        Assert.Equal(JsonValueKind.Null, broadcast.GetProperty("segment_id").ValueKind);
        Assert.Equal(0, broadcast.GetProperty("inclusive_tags").GetArrayLength());
        Assert.False(broadcast.GetProperty("approved").GetBoolean());
        Assert.False(broadcast.TryGetProperty("name", out _));
    }

    [Fact]
    public async Task Update_validation()
    {
        var service = new BentoBroadcastService(new FakeBento().Client());

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateBroadcastAsync("1", new BroadcastUpdate()));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateBroadcastAsync("1", new BroadcastUpdate { BatchSizePerHour = 5 }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateBroadcastAsync("1", new BroadcastUpdate { SegmentId = "2", RemoveSegment = true }));
    }

    [Fact]
    public async Task Create_reads_created_drafts_and_failures()
    {
        var bento = new FakeBento().Returns("""
            {"results":1,"failed":1,"broadcasts":[{"id":10,"template_id":11,"name":"A","dashboard_url":"https://app/x"}],
            "failures":[{"index":1,"name":"B","error":"author not found"}]}
            """);

        var result = await new BentoBroadcastService(bento.Client()).CreateBatchBroadcastsAsync(new[]
        {
            new BroadcastRequest("A", "s", "<p>{{ visitor.unsubscribe_url }}</p>", BroadcastTypes.Raw, new ContactInfo("n@b.com")),
            new BroadcastRequest("B", "s", "<p>x</p>", BroadcastTypes.Plain, null) { AuthorId = 3, InboxSnippet = "Hi" }
        });

        Assert.Equal("https://app/x", result.Broadcasts![0].DashboardUrl);
        Assert.Equal("author not found", result.Failures![0].Error);
        var second = bento.Last.Json.GetProperty("broadcasts")[1];
        Assert.Equal(3, second.GetProperty("author_id").GetInt32());
        Assert.Equal("Hi", second.GetProperty("inbox_snippet").GetString());
        Assert.False(second.TryGetProperty("from", out _));
    }

    [Fact]
    public async Task Create_validation()
    {
        var service = new BentoBroadcastService(new FakeBento().Client());
        var valid = new BroadcastRequest("A", "s", "c", BroadcastTypes.Plain, new ContactInfo("n@b.com"));

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateBroadcastAsync(valid with { From = null }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateBroadcastAsync(valid with { AuthorId = 3 }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateBroadcastAsync(valid with { Approved = true }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateBatchBroadcastsAsync(Enumerable.Repeat(valid, 16)));
    }

    [Fact]
    public async Task Authors_are_listed()
    {
        var bento = new FakeBento().Returns("""{"data":[{"id":"3","type":"author","attributes":{"name":"News","email":"news@b.com"}}]}""");

        var author = Assert.Single(await new BentoBroadcastService(bento.Client()).GetAuthorsAsync(1));

        Assert.Equal("fetch/authors?page=1&site_uuid=site-1", bento.Last.Path);
        Assert.Equal("news@b.com", author.Attributes!.Email);
    }
}

public sealed class StatsAndUtilityServiceTests
{
    [Fact]
    public async Task Stats_use_one_site_uuid_and_fail_loudly()
    {
        var bento = new FakeBento().Returns("""{"user_count":3,"subscriber_count":2,"unsubscriber_count":1}""");
        var service = new BentoStatsService(bento.Client(o => o.MaxRetries = 0));

        Assert.Equal(2, (await service.GetSiteStatsAsync(new SiteStatsRequest())).SubscriberCount);
        Assert.Equal("stats/site?site_uuid=site-1", bento.Last.Path);

        await service.GetSegmentStatsAsync(new SegmentStatsRequest { SiteUuid = "other", SegmentId = "s 1" });
        Assert.Equal("stats/segment?site_uuid=other&segment_id=s%201", bento.Last.Path);

        bento.Returns("""{"error":"rate"}""", (HttpStatusCode)429);
        await Assert.ThrowsAsync<BentoException>(() => service.GetSiteStatsAsync(new SiteStatsRequest()));
    }

    [Fact]
    public async Task Ads_stats_send_their_filters()
    {
        var bento = new FakeBento().Returns("""
            {"dimension":"source","totals":{"signups":10,"customers":2,"revenueCents":9900,"revenueCurrency":"USD"},
             "breakdown":[{"key":"youtube","signups":6,"revenueCents":9900}]}
            """);

        var stats = await new BentoStatsService(bento.Client()).GetAdsStatsAsync(new AdsStatsRequest
        {
            Dimension = AdsStatsDimensions.Campaign,
            StartDate = "last week"
        });

        Assert.Equal("stats/ads?dimension=campaign&start_date=last%20week&site_uuid=site-1", bento.Last.Path);
        Assert.Equal(9900, stats.Totals!.RevenueCents);
        Assert.Equal("youtube", stats.Breakdown![0].Key);
    }

    [Theory]
    [InlineData("""{"query":"example.com","description":"x","results":{"spamhaus":true}}""")]
    [InlineData("""{"data":[{"query":"example.com","description":"x","results":{"spamhaus":true}}]}""")]
    public async Task Blacklist_uses_the_new_path_and_reads_an_object(string body)
    {
        var bento = new FakeBento().Returns(body);

        var result = await new BentoBlacklistService(bento.Client()).GetBlacklistStatusAsync(new BlacklistStatusRequest(Domain: "example.com"));

        Assert.Equal("experimental/blacklist?domain=example.com&site_uuid=site-1", bento.Last.Path);
        Assert.True(result.Results!.Spamhaus);
    }

    [Fact]
    public async Task Blacklist_needs_exactly_one_of_domain_and_ip()
    {
        var service = new BentoBlacklistService(new FakeBento().Client());

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetBlacklistStatusAsync(new BlacklistStatusRequest()));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetBlacklistStatusAsync(new BlacklistStatusRequest("example.com", "1.2.3.4")));
    }

    [Fact]
    public async Task Data_deletion_is_queued_not_found_or_an_error()
    {
        var bento = new FakeBento()
            .Returns("""{"status":"queued_for_anonymization"}""", HttpStatusCode.Accepted)
            .Returns("""{"error":"visitor_not_found"}""", HttpStatusCode.NotFound)
            .Returns("""{"error":"bad"}""", HttpStatusCode.UnprocessableEntity);
        var service = new BentoDataDeletionService(bento.Client());

        Assert.Equal(DataDeletionOutcome.Queued, await service.RequestDeletionAsync("a@b.com"));
        Assert.Equal("data_deletion_requests?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("a@b.com", bento.Last.Json.GetProperty("data_deletion_request").GetProperty("email").GetString());
        Assert.Equal("site-1", bento.Last.Json.GetProperty("site_uuid").GetString());

        Assert.Equal(DataDeletionOutcome.NotFound, await service.RequestDeletionAsync("a@b.com"));
        await Assert.ThrowsAsync<BentoException>(() => service.RequestDeletionAsync("a@b.com"));
    }

    [Fact]
    public void Every_service_resolves_from_dependency_injection()
    {
        var services = new ServiceCollection().AddLogging().AddBentoClient(o =>
        {
            o.PublishableKey = "p";
            o.SecretKey = "s";
            o.SiteUuid = "site-1";
        });
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        var interfaces = typeof(IBentoClient).Assembly.GetTypes()
            .Where(t => t.IsInterface && t.Namespace == "Bento.Services" && t.Name.StartsWith("IBento"));
        foreach (var type in interfaces)
        {
            Assert.NotNull(scope.ServiceProvider.GetService(type));
        }
    }
}

public sealed class ExportServiceTests
{
    [Fact]
    public async Task Subscriber_export_pages_until_the_cursor_runs_out()
    {
        var bento = new FakeBento()
            .Returns("""{"data":[{"id":"1","type":"visitors","attributes":{"email":"a@b.com","cached_tag_ids":["7"]}}],"meta":{"next_cursor":"c2","limit":1}}""")
            .Returns("""{"data":[],"meta":{"next_cursor":"c3","limit":1}}""")
            .Returns("""{"data":[{"id":"2","type":"visitors","attributes":{"email":"c@d.com"}}],"meta":{"next_cursor":null,"limit":1}}""");
        var request = new SubscriberExportRequest
        {
            Limit = 1,
            Tags = new[] { "lead" },
            CreatedAt = new DateFilter { Gt = "2026-11-23T00:00:00Z" }
        };

        var emails = new List<string?>();
        await foreach (var subscriber in new BentoExportService(bento.Client()).ExportAllSubscribersAsync(request))
        {
            emails.Add(subscriber.Attributes!.Email);
        }

        Assert.Equal(new[] { "a@b.com", "c@d.com" }, emails);
        Assert.Equal(3, bento.Requests.Count);
        Assert.Equal("fetch/exports?limit=1&tags=lead&created_at%5Bgt%5D=2026-11-23T00%3A00%3A00Z&site_uuid=site-1", bento.Requests[0].Path);
        Assert.Equal("fetch/exports?limit=1&cursor=c3&tags=lead&created_at%5Bgt%5D=2026-11-23T00%3A00%3A00Z&site_uuid=site-1", bento.Requests[2].Path);
    }

    [Fact]
    public async Task Event_export_sends_the_time_window_and_stops_when_truncated()
    {
        var bento = new FakeBento()
            .Returns("""{"data":[{"id":"e1","type":"events","attributes":{"uuid":"e1","type":"$purchase","email":null,"data":{}}}],"meta":{"next_cursor":"c2","limit":1,"truncated":true}}""");

        var events = new List<BentoResource<ExportedEventAttributes>>();
        await foreach (var item in new BentoExportService(bento.Client()).ExportAllEventsAsync(new EventExportRequest
                       {
                           Type = "$purchase",
                           CreatedAt = new EventTimeFilter { Gte = new DateTimeOffset(2026, 10, 21, 13, 0, 0, TimeSpan.FromHours(3)) }
                       }))
        {
            events.Add(item);
        }

        Assert.Single(events);
        Assert.Single(bento.Requests);
        Assert.Equal("fetch/exports/events?type=%24purchase&created_at%5Bgte%5D=2026-10-21T13%3A00%3A00.0000000%2B03%3A00&site_uuid=site-1",
            bento.Last.Path);
    }

    [Fact]
    public async Task Export_validation_and_errors()
    {
        var bento = new FakeBento().Returns("""{"error":"Turn on \"Allow Export and Search API\""}""", HttpStatusCode.UnprocessableEntity);
        var service = new BentoExportService(bento.Client());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ExportSubscribersAsync(new SubscriberExportRequest { Limit = 1001 }));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ExportEventsAsync(new EventExportRequest()));
        var error = await Assert.ThrowsAsync<BentoException>(() => service.ExportSubscribersAsync(new SubscriberExportRequest()));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
    }
}
