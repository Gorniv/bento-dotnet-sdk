using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class SequenceServiceTests
{
    // Response examples from https://bentonow.com/docs/sequences_api
    private const string SequencesExample = """
        {
          "data": [
            {
              "id": "123",
              "type": "sequence",
              "attributes": {
                "name": "Welcome Sequence",
                "created_at": "2024-08-06T05:44:04.433Z",
                "email_templates": [
                  {
                    "id": 1234,
                    "subject": "Welcome to our platform!",
                    "stats": {
                      "open_rate": 0.45,
                      "click_rate": 0.12
                    }
                  },
                  {
                    "id": 1235,
                    "subject": "Getting started guide",
                    "stats": {
                      "open_rate": 0.38,
                      "click_rate": 0.08
                    }
                  }
                ]
              }
            }
          ]
        }
        """;

    private const string CreatedExample = """
        {
          "data": {
            "id": 12345,
            "type": "email_template",
            "attributes": {
              "name": "Welcome to Bento",
              "subject": "Welcome to Bento",
              "html": "<h1>Hello {{ visitor.first_name }}</h1>",
              "created_at": "2026-02-15T10:30:00Z",
              "stats": null
            }
          }
        }
        """;

    private static (FakeBento Bento, BentoSequenceService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoSequenceService(bento.Client()));
    }

    private static SequenceEmailRequest Email => new("Welcome to Bento", "<h1>Hello {{ visitor.first_name }}</h1>");

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoSequenceService(null!));
    }

    [Fact]
    public async Task Get_sequences_lists_the_docs_example()
    {
        var (bento, service) = Create(SequencesExample);

        var sequences = await service.GetSequencesAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/sequences?site_uuid=site-1", bento.Last.Path);
        var sequence = Assert.Single(sequences);
        Assert.Equal("123", sequence.Id);
        Assert.Equal("sequence", sequence.Type);
        Assert.Equal("Welcome Sequence", sequence.Attributes!.Name);
        Assert.Equal(new DateTimeOffset(2024, 8, 6, 5, 44, 4, 433, TimeSpan.Zero), sequence.Attributes.CreatedAt);
        Assert.Equal(2, sequence.Attributes.EmailTemplates!.Count);
        var first = sequence.Attributes.EmailTemplates[0];
        Assert.Equal("1234", first.Id);
        Assert.Equal("Welcome to our platform!", first.Subject);
        Assert.Equal(0.45, first.Stats!.Value.GetProperty("open_rate").GetDouble());
        Assert.Null(first.DisplayOrder);
    }

    [Fact]
    public async Task Get_sequences_sends_the_page()
    {
        var (bento, service) = Create(SequencesExample);

        var response = await service.GetSequencesAsync<JsonElement>(2);

        Assert.True(response.Success);
        Assert.Equal("fetch/sequences?page=2&site_uuid=site-1", bento.Last.Path);
    }

    [Fact]
    public async Task Get_sequences_rejects_pages_below_one()
    {
        var (bento, service) = Create(SequencesExample);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetSequencesAsync(0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.GetSequencesAsync<JsonElement>(-1));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Get_sequences_failure_throws()
    {
        var (_, service) = Create("""{"error":"boom"}""", HttpStatusCode.InternalServerError);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.GetSequencesAsync());

        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
    }

    [Fact]
    public async Task Get_sequences_without_data_is_an_empty_page()
    {
        var (_, service) = Create("""{"data":[]}""");

        Assert.Empty(await service.GetSequencesAsync(5));
    }

    [Fact]
    public async Task Create_sequence_email_posts_the_template_and_reads_the_created_one()
    {
        var (bento, service) = Create(CreatedExample, HttpStatusCode.Created);

        var created = await service.CreateSequenceEmailAsync("123", Email with
        {
            DelayInterval = SequenceDelayInterval.Days,
            DelayIntervalCount = 7,
            InboxSnippet = "Start here",
            EditorChoice = "plain"
        });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/sequences/123/emails/templates?site_uuid=site-1", bento.Last.Path);
        var body = bento.Last.Json;
        Assert.Equal("site-1", body.GetProperty("site_uuid").GetString());
        var template = body.GetProperty("email_template");
        Assert.Equal("Welcome to Bento", template.GetProperty("subject").GetString());
        Assert.Equal("<h1>Hello {{ visitor.first_name }}</h1>", template.GetProperty("html").GetString());
        Assert.Equal("days", template.GetProperty("delay_interval").GetString());
        Assert.Equal(7, template.GetProperty("delay_interval_count").GetInt32());
        Assert.Equal("Start here", template.GetProperty("inbox_snippet").GetString());
        Assert.Equal("plain", template.GetProperty("editor_choice").GetString());
        Assert.Equal(6, template.EnumerateObject().Count());

        Assert.Equal("12345", created.Id);
        Assert.Equal("email_template", created.Type);
        Assert.Equal("Welcome to Bento", created.Attributes!.Name);
        Assert.Equal("Welcome to Bento", created.Attributes.Subject);
        Assert.Equal("<h1>Hello {{ visitor.first_name }}</h1>", created.Attributes.Html);
        Assert.Equal(new DateTimeOffset(2026, 2, 15, 10, 30, 0, TimeSpan.Zero), created.Attributes.CreatedAt);
        Assert.Null(created.Attributes.Stats);
    }

    [Fact]
    public async Task Create_sequence_email_sends_only_set_fields_and_escapes_the_id()
    {
        var (bento, service) = Create(CreatedExample, HttpStatusCode.Created);

        await service.CreateSequenceEmailAsync<JsonElement>("seq/1", Email with { Cc = "team@example.com" });

        Assert.Equal("fetch/sequences/seq%2F1/emails/templates?site_uuid=site-1", bento.Last.Path);
        var template = bento.Last.Json.GetProperty("email_template");
        Assert.Equal(new[] { "subject", "html", "cc" }, template.EnumerateObject().Select(p => p.Name).ToArray());
    }

    public static TheoryData<int> InvalidEmails => new() { 0, 1, 2, 3, 4, 5, 6, 7, 8 };

    private static SequenceEmailRequest InvalidEmail(int index) => index switch
    {
        0 => Email with { Subject = "" },
        1 => Email with { Subject = null! },
        2 => Email with { Html = " " },
        3 => Email with { DelayInterval = "weeks", DelayIntervalCount = 1 },
        4 => Email with { DelayInterval = "Days", DelayIntervalCount = 1 },
        5 => Email with { DelayInterval = "days", DelayIntervalCount = 0 },
        6 => Email with { DelayInterval = "days", DelayIntervalCount = 1000 },
        7 => Email with { DelayInterval = "days" },
        _ => Email with { DelayIntervalCount = 3 }
    };

    [Theory]
    [MemberData(nameof(InvalidEmails))]
    public async Task Create_sequence_email_rejects_invalid_emails_before_sending(int index)
    {
        var (bento, service) = Create(CreatedExample, HttpStatusCode.Created);
        var email = InvalidEmail(index);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSequenceEmailAsync("123", email));
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateSequenceEmailAsync<JsonElement>("123", email));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Create_sequence_email_accepts_the_delay_bounds()
    {
        var (bento, service) = Create(CreatedExample, HttpStatusCode.Created);

        await service.CreateSequenceEmailAsync("123", Email with { DelayInterval = "minutes", DelayIntervalCount = 1 });
        await service.CreateSequenceEmailAsync("123", Email with { DelayInterval = "months", DelayIntervalCount = 999 });

        Assert.Equal(2, bento.Requests.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Create_sequence_email_requires_a_sequence_id(string? id)
    {
        var (bento, service) = Create(CreatedExample);

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.CreateSequenceEmailAsync(id!, Email));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Create_sequence_email_requires_an_email()
    {
        var (_, service) = Create(CreatedExample);

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateSequenceEmailAsync("123", null!));
    }

    [Fact]
    public async Task Create_sequence_email_failure_throws()
    {
        var (_, service) = Create("""{"error":"Sequence not found"}""", HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<BentoException>(() => service.CreateSequenceEmailAsync("999", Email));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Contains("Sequence not found", error.Message);
    }
}
