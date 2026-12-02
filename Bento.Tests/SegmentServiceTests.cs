using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class SegmentServiceTests
{
    // Response examples from https://bentonow.com/docs/segments_api
    private const string SegmentsExample = """
        {
          "data": [
            {
              "id": "seg_12345",
              "type": "segments",
              "attributes": {
                "name": "Customers",
                "description": "People with the customer tag",
                "visitor_event_query": "{\"condition\":\"AND\",\"rules\":[]}",
                "created_at": "2026-04-20T00:00:00.000Z",
                "updated_at": "2026-04-20T00:00:00.000Z"
              }
            }
          ]
        }
        """;

    private const string SegmentExample = """
        {
          "data": {
            "id": "seg_12345",
            "type": "segments",
            "attributes": {
              "name": "Customers",
              "description": "People with the customer tag",
              "visitor_event_query": "{\"condition\":\"AND\",\"rules\":[]}",
              "created_at": "2026-04-20T00:00:00.000Z",
              "updated_at": "2026-04-20T00:00:00.000Z"
            }
          }
        }
        """;

    private const string MatchExample = """
        {
          "data": {
            "segment_id": "seg_12345",
            "email": "person@example.com",
            "match": true
          }
        }
        """;

    private const string UpdateExample = """
        {
          "data": {
            "id": "seg_12345",
            "type": "segments",
            "attributes": {
              "name": "Engaged VIPs",
              "description": "Subscribed VIPs who purchased in the last 30 days",
              "visitor_event_query": "{\"condition\":\"AND\",\"rules\":[{\"condition\":\"AND\",\"data\":{\"groupType\":\"visitor\"},\"rules\":[]}]}",
              "created_at": "2026-11-17T10:00:00.000Z",
              "updated_at": "2026-11-17T10:00:00.000Z"
            }
          }
        }
        """;

    private const string Query = """
        {
          "condition": "AND",
          "rules": [
            {
              "condition": "AND",
              "data": { "groupType": "visitor" },
              "rules": [
                { "id": "subscription_status", "field": "subscription_status", "operator": "equal", "value": "is_subscribed" },
                { "id": "cached_tag_ids", "field": "cached_tag_ids", "operator": "contains", "value": "123" }
              ]
            }
          ]
        }
        """;

    private static (FakeBento Bento, BentoSegmentService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoSegmentService(bento.Client()));
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoSegmentService(null!));
    }

    [Fact]
    public async Task Get_segments_lists_the_docs_example()
    {
        var (bento, service) = Create(SegmentsExample);

        var segments = await service.GetSegmentsAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/segments?site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);
        var segment = Assert.Single(segments);
        Assert.Equal("seg_12345", segment.Id);
        Assert.Equal("segments", segment.Type);
        Assert.Equal("Customers", segment.Attributes!.Name);
        Assert.Equal("People with the customer tag", segment.Attributes.Description);
        Assert.Equal("""{"condition":"AND","rules":[]}""", segment.Attributes.VisitorEventQuery);
        Assert.Equal(new DateTimeOffset(2026, 4, 20, 0, 0, 0, TimeSpan.Zero), segment.Attributes.CreatedAt);
        Assert.Equal("AND", segment.Attributes.ParseVisitorEventQuery()!.Value.GetProperty("condition").GetString());
    }

    [Fact]
    public async Task Get_segments_generic_returns_the_raw_response()
    {
        var (bento, service) = Create(SegmentsExample);

        var response = await service.GetSegmentsAsync<JsonElement>();

        Assert.True(response.Success);
        Assert.Equal("seg_12345", response.Data.GetProperty("data")[0].GetProperty("id").GetString());
        Assert.Equal("fetch/segments?site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Get_segments_failure_throws()
    {
        var (_, service) = Create("""{"error":"Unauthorized"}""", HttpStatusCode.Unauthorized);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetSegmentsAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
    }

    [Fact]
    public async Task Get_segment_reads_one_segment_and_escapes_the_id()
    {
        var (bento, service) = Create(SegmentExample);

        var segment = await service.GetSegmentAsync("seg_12345");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/segments/seg_12345?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("seg_12345", segment!.Id);
        Assert.Equal("Customers", segment.Attributes!.Name);
        Assert.Equal(new DateTimeOffset(2026, 4, 20, 0, 0, 0, TimeSpan.Zero), segment.Attributes.UpdatedAt);

        await service.GetSegmentAsync<JsonElement>("a b?c");
        Assert.Equal("fetch/segments/a%20b%3Fc?site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Get_segment_returns_null_on_404_and_throws_on_other_failures()
    {
        var (_, missing) = Create("""{"error":"Not found"}""", HttpStatusCode.NotFound);
        Assert.Null(await missing.GetSegmentAsync("seg_404"));

        var (_, failing) = Create("""{"error":"boom"}""", HttpStatusCode.InternalServerError);
        var error = await Assert.ThrowsAsync<BentoException>(() => failing.GetSegmentAsync("seg_1"));
        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
        Assert.Contains("Get segment", error.Message);
    }

    [Fact]
    public async Task Visitor_event_query_sent_as_an_object_is_read_as_json_text()
    {
        var (_, service) = Create("""
            { "data": { "id": 7, "type": "segments", "attributes": { "name": "VIP", "visitor_event_query": { "condition": "OR", "rules": [] } } } }
            """);

        var segment = await service.GetSegmentAsync("7");

        Assert.Equal("7", segment!.Id);
        Assert.Equal("""{ "condition": "OR", "rules": [] }""", segment.Attributes!.VisitorEventQuery);
        Assert.Equal("OR", segment.Attributes.ParseVisitorEventQuery()!.Value.GetProperty("condition").GetString());
        Assert.Null(segment.Attributes.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Segment_id_is_required(string? id)
    {
        var (bento, service) = Create();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetSegmentAsync(id!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.MatchSegmentAsync(id!, "a@b.com"));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.UpdateSegmentAsync(id!, new SegmentUpdateRequest { Name = "x" }));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Match_segment_posts_the_email_in_the_body()
    {
        var (bento, service) = Create(MatchExample);

        var match = await service.MatchSegmentAsync("seg_12345", "person@example.com");

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/segments/seg_12345/match?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("person@example.com", bento.Last.Json.GetProperty("email").GetString());
        Assert.Equal("site-1", bento.Last.Json.GetProperty("site_uuid").GetString());
        Assert.Equal(2, bento.Last.Json.EnumerateObject().Count());
        Assert.Equal("seg_12345", match.SegmentId);
        Assert.Equal("person@example.com", match.Email);
        Assert.True(match.Match);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Match_segment_requires_an_email(string? email)
    {
        var (bento, service) = Create(MatchExample);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.MatchSegmentAsync("seg_1", email!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.MatchSegmentAsync<JsonElement>("seg_1", email!));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Match_segment_failure_throws_with_the_status()
    {
        var (_, service) = Create("""{"error":"Invalid email"}""", HttpStatusCode.UnprocessableEntity);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.MatchSegmentAsync("seg_1", "not-an-email"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
        Assert.Contains("Invalid email", error.Message);
    }

    [Fact]
    public async Task Update_segment_patches_name_description_and_query_object()
    {
        var (bento, service) = Create(UpdateExample);
        using var query = JsonDocument.Parse(Query);

        var segment = await service.UpdateSegmentAsync("seg_12345", new SegmentUpdateRequest
        {
            Name = "Engaged VIPs",
            Description = "Subscribed VIPs who purchased in the last 30 days",
            VisitorEventQuery = query.RootElement
        });

        Assert.Equal("PATCH", bento.Last.Method.Method);
        Assert.Equal("fetch/segments/seg_12345?site_uuid=site-1", bento.Last.Path);
        var body = bento.Last.Json;
        Assert.Equal("site-1", body.GetProperty("site_uuid").GetString());
        var sent = body.GetProperty("segment");
        Assert.Equal("Engaged VIPs", sent.GetProperty("name").GetString());
        Assert.Equal("Subscribed VIPs who purchased in the last 30 days", sent.GetProperty("description").GetString());
        Assert.Equal(JsonValueKind.Object, sent.GetProperty("visitor_event_query").ValueKind);
        Assert.Equal("cached_tag_ids",
            sent.GetProperty("visitor_event_query").GetProperty("rules")[0].GetProperty("rules")[1].GetProperty("id").GetString());

        Assert.Equal("seg_12345", segment.Id);
        Assert.Equal("Engaged VIPs", segment.Attributes!.Name);
        Assert.Equal("visitor", segment.Attributes.ParseVisitorEventQuery()!.Value
            .GetProperty("rules")[0].GetProperty("data").GetProperty("groupType").GetString());
    }

    [Fact]
    public async Task Update_segment_sends_only_set_fields_and_a_query_string_as_is()
    {
        var (bento, service) = Create(UpdateExample);

        await service.UpdateSegmentAsync("seg_12345", new SegmentUpdateRequest { Name = "Renamed" });
        var segment = bento.Last.Json.GetProperty("segment");
        Assert.Equal("Renamed", segment.GetProperty("name").GetString());
        Assert.Single(segment.EnumerateObject());

        const string text = """{"condition":"OR","rules":[]}""";
        await service.UpdateSegmentAsync<JsonElement>("seg_12345", new SegmentUpdateRequest { VisitorEventQuery = text, Description = "" });
        segment = bento.Last.Json.GetProperty("segment");
        Assert.Equal(JsonValueKind.String, segment.GetProperty("visitor_event_query").ValueKind);
        Assert.Equal(text, segment.GetProperty("visitor_event_query").GetString());
        Assert.Equal("", segment.GetProperty("description").GetString());
        Assert.False(segment.TryGetProperty("name", out _));
    }

    [Fact]
    public async Task Update_segment_accepts_an_anonymous_query_object()
    {
        var (bento, service) = Create(UpdateExample);

        await service.UpdateSegmentAsync("seg_12345", new SegmentUpdateRequest
        {
            VisitorEventQuery = new { condition = "AND", rules = new object[] { new { id = "email", field = "email", @operator = "is_not_null" } } }
        });

        var query = bento.Last.Json.GetProperty("segment").GetProperty("visitor_event_query");
        Assert.Equal("is_not_null", query.GetProperty("rules")[0].GetProperty("operator").GetString());
    }

    public static TheoryData<SegmentUpdateRequest> InvalidUpdates => new()
    {
        new SegmentUpdateRequest(),
        new SegmentUpdateRequest { Name = "" },
        new SegmentUpdateRequest { Name = "   ", Description = "ok" },
        new SegmentUpdateRequest { VisitorEventQuery = "not json" },
        new SegmentUpdateRequest { VisitorEventQuery = "[1,2]" },
        new SegmentUpdateRequest { VisitorEventQuery = new[] { 1, 2 } },
        new SegmentUpdateRequest { VisitorEventQuery = 42 },
        new SegmentUpdateRequest { VisitorEventQuery = default(JsonElement) }
    };

    [Theory]
    [MemberData(nameof(InvalidUpdates))]
    public async Task Update_segment_rejects_invalid_requests_before_sending(SegmentUpdateRequest update)
    {
        var (bento, service) = Create(UpdateExample);

        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateSegmentAsync("seg_1", update));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateSegmentAsync<JsonElement>("seg_1", update));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Update_segment_requires_a_request()
    {
        var (_, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateSegmentAsync("seg_1", null!));
    }

    [Fact]
    public async Task Update_segment_failure_throws_with_bentos_errors()
    {
        var (_, service) = Create("""
            {
              "error": "visitor_event_query is invalid",
              "errors": [
                "visitor_event_query.rules[0].rules[1]: unknown visitor filter 'tags'"
              ]
            }
            """, HttpStatusCode.UnprocessableEntity);

        var error = await Assert.ThrowsAsync<BentoException>(() =>
            service.UpdateSegmentAsync("seg_1", new SegmentUpdateRequest { VisitorEventQuery = Query }));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
        Assert.Contains("unknown visitor filter 'tags'", error.Message);
    }
}
