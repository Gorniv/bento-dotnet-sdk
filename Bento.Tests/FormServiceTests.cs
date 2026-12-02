using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class FormServiceTests
{
    // Not in the API reference: built from the FormResponse types of the official Node SDK (src/sdk/forms/types.ts).
    private const string ResponsesJson = """
        {
          "data": [
            {
              "id": "resp_1",
              "type": "form_responses",
              "attributes": {
                "uuid": "8c1e2f6a-1111-2222-3333-444455556666",
                "data": {
                  "browser": { "height": "900", "user_agent": "Mozilla/5.0", "width": 1440 },
                  "date": "2026-11-30T12:00:00.000Z",
                  "details": { "source": "landing" },
                  "fields": { "email": "jane@example.com", "first_name": "Jane" },
                  "id": "evt_1",
                  "identity": { "email": "jane@example.com" },
                  "ip": "203.0.113.7",
                  "location": {
                    "city_name": "Berlin",
                    "continent_code": "EU",
                    "country_code2": "DE",
                    "country_code3": "DEU",
                    "country_name": "Germany",
                    "ip": "203.0.113.7",
                    "latitude": 52.52,
                    "longitude": 13.405,
                    "postal_code": "10115",
                    "real_region_name": "Berlin",
                    "region_name": "BE",
                    "request": "203.0.113.7"
                  },
                  "page": {
                    "host": "acme.com",
                    "path": "/signup",
                    "protocol": "https:",
                    "referrer": "https://google.com/",
                    "url": "https://acme.com/signup"
                  },
                  "site": "site-1",
                  "type": "$form_submitted",
                  "visit": "visit-1",
                  "visitor": "visitor-1"
                }
              }
            }
          ]
        }
        """;

    private static (FakeBento Bento, BentoFormService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoFormService(bento.Client(o => o.MaxRetries = 0)));
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoFormService(null!));
    }

    [Fact]
    public async Task Get_responses_reads_the_node_sdk_shape()
    {
        var (bento, service) = Create(ResponsesJson);

        var responses = await service.GetResponsesAsync("form-id-123");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/responses?id=form-id-123&site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);

        var response = Assert.Single(responses);
        Assert.Equal("resp_1", response.Id);
        Assert.Equal("form_responses", response.Type);
        Assert.Equal("8c1e2f6a-1111-2222-3333-444455556666", response.Attributes!.Uuid);
        var data = response.Attributes.Data!;
        Assert.Equal("evt_1", data.Id);
        Assert.Equal("$form_submitted", data.Type);
        Assert.Equal("2026-11-30T12:00:00.000Z", data.Date);
        Assert.Equal("Jane", data.Fields!.Value.GetProperty("first_name").GetString());
        Assert.Equal("landing", data.Details!.Value.GetProperty("source").GetString());
        Assert.Equal("jane@example.com", data.Identity!.Email);
        Assert.Equal("203.0.113.7", data.Ip);
        Assert.Equal("site-1", data.Site);
        Assert.Equal("visit-1", data.Visit);
        Assert.Equal("visitor-1", data.Visitor);
        Assert.Equal("900", data.Browser!.Height);
        Assert.Equal("1440", data.Browser.Width);
        Assert.Equal("Mozilla/5.0", data.Browser.UserAgent);
        Assert.Equal("Berlin", data.Location!.CityName);
        Assert.Equal("EU", data.Location.ContinentCode);
        Assert.Equal("DE", data.Location.CountryCode2);
        Assert.Equal("DEU", data.Location.CountryCode3);
        Assert.Equal("Germany", data.Location.CountryName);
        Assert.Equal(52.52, data.Location.Latitude);
        Assert.Equal(13.405, data.Location.Longitude);
        Assert.Equal("10115", data.Location.PostalCode);
        Assert.Equal("Berlin", data.Location.RealRegionName);
        Assert.Equal("BE", data.Location.RegionName);
        Assert.Equal("203.0.113.7", data.Location.Request);
        Assert.Equal("acme.com", data.Page!.Host);
        Assert.Equal("/signup", data.Page.Path);
        Assert.Equal("https:", data.Page.Protocol);
        Assert.Equal("https://google.com/", data.Page.Referrer);
        Assert.Equal("https://acme.com/signup", data.Page.Url);
    }

    [Fact]
    public async Task Form_identifier_is_escaped_once_by_the_client()
    {
        var (bento, service) = Create(ResponsesJson);

        var response = await service.GetResponsesAsync<JsonElement>("my form/1");

        Assert.True(response.Success);
        Assert.Equal("fetch/responses?id=my%20form%2F1&site_uuid=site-1", bento.Last.Path);
    }

    [Theory]
    [InlineData("""{"data":[]}""")]
    [InlineData("""{"data":null}""")]
    [InlineData("{}")]
    public async Task No_responses_is_an_empty_list(string json)
    {
        var (_, service) = Create(json);

        Assert.Empty(await service.GetResponsesAsync("form-id-123"));
    }

    [Fact]
    public async Task Missing_parts_are_null()
    {
        var (_, service) = Create("""{"data":[{"id":1,"type":"form_responses","attributes":{"uuid":"u","data":{"fields":{"email":"a@b.com"}}}}]}""");

        var data = Assert.Single(await service.GetResponsesAsync("f")).Attributes!.Data!;

        Assert.Equal("a@b.com", data.Fields!.Value.GetProperty("email").GetString());
        Assert.Null(data.Browser);
        Assert.Null(data.Location);
        Assert.Null(data.Details);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Form_identifier_is_required(string id)
    {
        var (bento, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.GetResponsesAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => service.GetResponsesAsync(id));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Typed_method_throws_bento_exception_on_errors()
    {
        var (_, service) = Create("""{"error":"Unauthorized"}""", HttpStatusCode.Unauthorized);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetResponsesAsync("form-id-123"));

        Assert.Equal(HttpStatusCode.Unauthorized, error.StatusCode);
        Assert.Contains("Unauthorized", error.Message);
    }
}
