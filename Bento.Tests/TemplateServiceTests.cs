using System.Net;
using System.Text.Json;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class TemplateServiceTests
{
    // Response examples from https://bentonow.com/docs/email_templates_api
    private const string TemplateJson = """
        {
          "data": {
            "id": 1234,
            "type": "email_template",
            "attributes": {
              "id": 1234,
              "name": "Welcome Email",
              "subject": "Welcome to our platform!",
              "inbox_snippet": "Here's how to get started",
              "author_id": 12,
              "html": "<html><body><h1>Welcome!</h1><p>Thanks for joining us.</p></body></html>",
              "created_at": "2024-08-06T05:44:04.433Z",
              "stats": {
                "open_rate": 0.45,
                "click_rate": 0.12
              }
            }
          }
        }
        """;

    private const string UpdatedTemplateJson = """
        {
          "data": {
            "id": 1234,
            "type": "email_template",
            "attributes": {
              "id": 1234,
              "name": "Welcome Email",
              "subject": "Updated Welcome Email Subject",
              "inbox_snippet": "Three steps to your first send",
              "author_id": 12,
              "html": "<html><body><h1>Welcome!</h1><p>Updated content here.</p></body></html>",
              "created_at": "2024-08-06T05:44:04.433Z",
              "stats": {
                "open_rate": 0.45,
                "click_rate": 0.12
              }
            }
          }
        }
        """;

    private const string ValidRenderJson = """
        {
          "data": {
            "id": "render",
            "type": "email_render",
            "attributes": {
              "valid": true,
              "errors": [],
              "warnings": [
                { "field": "html", "line": 3, "message": "Undefined variable: visitor.fist_name" }
              ],
              "rendered": {
                "subject": "Hi Jane",
                "preview_text": "Your weekly update",
                "html": "<html>…<p>Hi Jane</p>…</html>",
                "text": "Hi Jane …",
                "from": "Acme Team <team@acme.com>",
                "to": "jane@example.com"
              },
              "rendered_as": "jane@example.com"
            }
          }
        }
        """;

    private const string InvalidRenderJson = """
        {
          "data": {
            "id": "render",
            "type": "email_render",
            "attributes": {
              "valid": false,
              "errors": [
                { "field": "subject", "line": 1, "message": "Liquid syntax error: Variable '{{' was not properly terminated" }
              ],
              "warnings": [],
              "rendered": null,
              "rendered_as": "jane@example.com"
            }
          }
        }
        """;

    private const string TestSendJson = """
        {
          "data": {
            "id": "c1f0a9e2b3d4",
            "type": "email_test",
            "attributes": {
              "status": "queued",
              "deliveries": [
                {
                  "to": "me@acme.com",
                  "status": "queued",
                  "job_id": "c1f0a9e2b3d4",
                  "queued_at": "2026-11-17T10:00:00Z"
                }
              ],
              "rendered": {
                "subject": "Hi Jane",
                "preview_text": "Your weekly update",
                "html": "<html>…</html>",
                "text": "Hi Jane …",
                "from": "Acme Team <team@acme.com>",
                "to": "me@acme.com"
              },
              "warnings": []
            }
          }
        }
        """;

    private static (FakeBento Bento, BentoTemplateService Service) Create(string? response = null, HttpStatusCode status = HttpStatusCode.OK)
    {
        var bento = new FakeBento();
        if (response != null) bento.Returns(response, status);
        return (bento, new BentoTemplateService(bento.Client(o => o.MaxRetries = 0)));
    }

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoTemplateService(null!));
    }

    [Fact]
    public async Task Get_template_reads_the_documented_example()
    {
        var (bento, service) = Create(TemplateJson);

        var template = await service.GetTemplateAsync("1234");

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("fetch/emails/templates/1234?site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);
        Assert.Equal("1234", template.Id);
        Assert.Equal("email_template", template.Type);
        var attributes = template.Attributes!;
        Assert.Equal("1234", attributes.Id);
        Assert.Equal("Welcome Email", attributes.Name);
        Assert.Equal("Welcome to our platform!", attributes.Subject);
        Assert.Equal("Here's how to get started", attributes.InboxSnippet);
        Assert.Equal("12", attributes.AuthorId);
        Assert.Contains("<h1>Welcome!</h1>", attributes.Html);
        Assert.Equal(new DateTimeOffset(2024, 8, 6, 5, 44, 4, 433, TimeSpan.Zero), attributes.CreatedAt);
        Assert.Equal(0.45, attributes.Stats!.OpenRate);
        Assert.Equal(0.12, attributes.Stats.ClickRate);
    }

    [Fact]
    public async Task Get_template_generic_returns_the_raw_response_and_escapes_the_id()
    {
        var (bento, service) = Create(TemplateJson);

        var response = await service.GetTemplateAsync<JsonElement>("a/b c");

        Assert.True(response.Success);
        Assert.Equal("fetch/emails/templates/a%2Fb%20c?site_uuid=site-1", bento.Last.Path);
        Assert.Equal(1234, response.Data.GetProperty("data").GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Template_null_attributes_and_unknown_stats_are_read()
    {
        var (_, service) = Create("""
            {"data":{"id":"7","type":"email_template","attributes":{"id":"7","inbox_snippet":null,"author_id":null,"stats":{"open_rate":null,"sent":3}}}}
            """);

        var attributes = (await service.GetTemplateAsync("7")).Attributes!;

        Assert.Null(attributes.InboxSnippet);
        Assert.Null(attributes.AuthorId);
        Assert.Null(attributes.Stats!.OpenRate);
        Assert.Equal(3, attributes.Stats.Other!["sent"].GetInt32());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Template_id_is_required(string? id)
    {
        var (bento, service) = Create();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.GetTemplateAsync(id!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.UpdateTemplateAsync(id!, new EmailTemplateUpdate { Subject = "x" }));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Update_template_patches_only_the_set_fields()
    {
        var (bento, service) = Create(UpdatedTemplateJson);

        var template = await service.UpdateTemplateAsync("1234", new EmailTemplateUpdate
        {
            Subject = "Updated Welcome Email Subject",
            InboxSnippet = "Three steps to your first send",
            Html = "<html><body><h1>Welcome!</h1><p>Updated content here.</p></body></html>",
            Type = "raw"
        });

        Assert.Equal("PATCH", bento.Last.Method.Method);
        Assert.Equal("fetch/emails/templates/1234?site_uuid=site-1", bento.Last.Path);
        var body = bento.Last.Json;
        var changes = body.GetProperty("email_template");
        Assert.Equal(new[] { "subject", "html", "inbox_snippet", "type" }, changes.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Updated Welcome Email Subject", changes.GetProperty("subject").GetString());
        Assert.Equal("<html><body><h1>Welcome!</h1><p>Updated content here.</p></body></html>", changes.GetProperty("html").GetString());
        Assert.Equal("Three steps to your first send", changes.GetProperty("inbox_snippet").GetString());
        Assert.Equal("raw", changes.GetProperty("type").GetString());
        Assert.Equal(new[] { "email_template", "site_uuid" }, body.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Updated Welcome Email Subject", template.Attributes!.Subject);
        Assert.Equal("Three steps to your first send", template.Attributes.InboxSnippet);

        await service.UpdateTemplateAsync<JsonElement>("1234", new EmailTemplateUpdate { Subject = "Only subject" });
        Assert.Equal("""{"email_template":{"subject":"Only subject"},"site_uuid":"site-1"}""", bento.Last.Body);
    }

    [Fact]
    public async Task Update_template_validates_the_changes()
    {
        var (bento, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.UpdateTemplateAsync("1", null!));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateTemplateAsync("1", new EmailTemplateUpdate()));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateTemplateAsync("1", new EmailTemplateUpdate { Type = "html" }));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Render_template_sends_a_numeric_template_id_in_the_body()
    {
        var (bento, service) = Create(ValidRenderJson);

        var render = await service.RenderEmailAsync(new EmailRenderRequest { TemplateId = "1234", Email = "jane@example.com" });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/emails/render?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("""{"template_id":1234,"email":"jane@example.com","site_uuid":"site-1"}""", bento.Last.Body);

        Assert.Equal("render", render.Id);
        Assert.Equal("email_render", render.Type);
        var attributes = render.Attributes!;
        Assert.True(attributes.Valid);
        Assert.Empty(attributes.Errors!);
        var warning = Assert.Single(attributes.Warnings!);
        Assert.Equal("html", warning.Field);
        Assert.Equal(3, warning.Line);
        Assert.Equal("Undefined variable: visitor.fist_name", warning.Message);
        Assert.Equal("Hi Jane", attributes.Rendered!.Subject);
        Assert.Equal("Your weekly update", attributes.Rendered.PreviewText);
        Assert.Equal("<html>…<p>Hi Jane</p>…</html>", attributes.Rendered.Html);
        Assert.Equal("Hi Jane …", attributes.Rendered.Text);
        Assert.Equal("Acme Team <team@acme.com>", attributes.Rendered.From);
        Assert.Equal("jane@example.com", attributes.Rendered.To);
        Assert.Equal("jane@example.com", attributes.RenderedAs);
    }

    [Fact]
    public async Task Broken_liquid_is_a_result_not_an_exception()
    {
        var (_, service) = Create(InvalidRenderJson);

        var attributes = (await service.RenderEmailAsync(new EmailRenderRequest { Subject = "Hi {{", Html = "<p>x</p>" })).Attributes!;

        Assert.False(attributes.Valid);
        var error = Assert.Single(attributes.Errors!);
        Assert.Equal("subject", error.Field);
        Assert.Equal(1, error.Line);
        Assert.StartsWith("Liquid syntax error", error.Message);
        Assert.Empty(attributes.Warnings!);
        Assert.Null(attributes.Rendered);
        Assert.Equal("jane@example.com", attributes.RenderedAs);
    }

    [Fact]
    public async Task Render_send_check_errors_have_a_null_line()
    {
        var (_, service) = Create("""
            {"data":{"id":"render","type":"email_render","attributes":{"valid":false,"errors":[{"field":"url_parameters","line":null,"message":"bad"}],"warnings":[],"rendered":null,"rendered_as":"a@b.com"}}}
            """);

        var error = Assert.Single((await service.RenderEmailAsync(new EmailRenderRequest { BroadcastId = "1" })).Attributes!.Errors!);

        Assert.Equal("url_parameters", error.Field);
        Assert.Null(error.Line);
    }

    [Theory]
    [InlineData("456", """{"broadcast_id":456,"site_uuid":"site-1"}""")]
    [InlineData("broadcast_abc123", """{"broadcast_id":"broadcast_abc123","site_uuid":"site-1"}""")]
    public async Task Render_broadcast_sends_numeric_ids_as_numbers(string id, string body)
    {
        var (bento, service) = Create(ValidRenderJson);

        await service.RenderEmailAsync<JsonElement>(new EmailRenderRequest { BroadcastId = id });

        Assert.Equal(body, bento.Last.Body);
    }

    [Fact]
    public async Task Render_raw_content_sends_subject_html_preview_and_type()
    {
        var (bento, service) = Create(ValidRenderJson);

        var response = await service.RenderEmailAsync<JsonElement>(new EmailRenderRequest
        {
            Subject = "Hi {{ visitor.first_name | default: \"there\" }}",
            PreviewText = "Your weekly update",
            Html = "<p>Hi {{ visitor.first_name }}</p>",
            Type = "plain"
        });

        Assert.True(response.Success);
        var json = bento.Last.Json;
        Assert.Equal("Hi {{ visitor.first_name | default: \"there\" }}", json.GetProperty("subject").GetString());
        Assert.Equal("<p>Hi {{ visitor.first_name }}</p>", json.GetProperty("html").GetString());
        Assert.Equal("Your weekly update", json.GetProperty("preview_text").GetString());
        Assert.Equal("plain", json.GetProperty("type").GetString());
        Assert.Equal("site-1", json.GetProperty("site_uuid").GetString());
        Assert.False(json.TryGetProperty("template_id", out _));
        Assert.False(json.TryGetProperty("email", out _));
    }

    public static TheoryData<string, EmailRenderRequest> InvalidRenderRequests => new()
    {
        { "no source", new EmailRenderRequest { Email = "jane@example.com" } },
        { "template and broadcast", new EmailRenderRequest { TemplateId = "1", BroadcastId = "2" } },
        { "template and raw", new EmailRenderRequest { TemplateId = "1", Subject = "s", Html = "h" } },
        { "broadcast and preview text", new EmailRenderRequest { BroadcastId = "2", PreviewText = "p" } },
        { "template and type", new EmailRenderRequest { TemplateId = "1", Type = "raw" } },
        { "subject without html", new EmailRenderRequest { Subject = "s" } },
        { "html without subject", new EmailRenderRequest { Html = "h" } },
        { "empty subject", new EmailRenderRequest { Subject = " ", Html = "h" } },
        { "unknown type", new EmailRenderRequest { Subject = "s", Html = "h", Type = "html" } },
        { "empty template id", new EmailRenderRequest { TemplateId = "" } },
        { "empty broadcast id", new EmailRenderRequest { BroadcastId = " " } },
        { "empty email", new EmailRenderRequest { TemplateId = "1", Email = "" } },
        { "over 512 KB", new EmailRenderRequest { Subject = "s", Html = new string('x', 512 * 1024 - 1), PreviewText = "pp" } },
        { "over 512 KB in UTF-8", new EmailRenderRequest { Subject = "s", Html = new string('я', 256 * 1024) } }
    };

    [Theory]
    [MemberData(nameof(InvalidRenderRequests))]
    public async Task Render_rejects_requests_that_break_the_documented_rules(string rule, EmailRenderRequest request)
    {
        var (bento, service) = Create();

        var error = await Assert.ThrowsAsync<ArgumentException>(() => service.RenderEmailAsync(request));

        Assert.False(string.IsNullOrEmpty(error.Message), rule);
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Render_accepts_raw_content_of_exactly_512_KB()
    {
        var (bento, service) = Create(ValidRenderJson);

        await service.RenderEmailAsync(new EmailRenderRequest { Subject = "s", Html = new string('x', 512 * 1024 - 3), PreviewText = "pp" });

        Assert.Single(bento.Requests);
    }

    [Fact]
    public async Task Render_requires_a_request()
    {
        var (_, service) = Create();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.RenderEmailAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.RenderEmailAsync<JsonElement>(null!));
    }

    [Fact]
    public async Task Test_send_posts_the_source_and_recipients_and_reads_the_documented_example()
    {
        var (bento, service) = Create(TestSendJson);

        var test = await service.SendTestEmailAsync(new EmailTestRequest
        {
            BroadcastId = "456",
            Email = "jane@example.com",
            To = new[] { "me@acme.com" }
        });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("fetch/emails/test?site_uuid=site-1", bento.Last.Path);
        Assert.Equal("""{"to":["me@acme.com"],"broadcast_id":456,"email":"jane@example.com","site_uuid":"site-1"}""", bento.Last.Body);

        Assert.Equal("c1f0a9e2b3d4", test.Id);
        Assert.Equal("email_test", test.Type);
        var attributes = test.Attributes!;
        Assert.Equal("queued", attributes.Status);
        var delivery = Assert.Single(attributes.Deliveries!);
        Assert.Equal("me@acme.com", delivery.To);
        Assert.Equal("queued", delivery.Status);
        Assert.Equal("c1f0a9e2b3d4", delivery.JobId);
        Assert.Equal(new DateTimeOffset(2026, 11, 17, 10, 0, 0, TimeSpan.Zero), delivery.QueuedAt);
        Assert.Equal("Hi Jane", attributes.Rendered!.Subject);
        Assert.Equal("me@acme.com", attributes.Rendered.To);
        Assert.Empty(attributes.Warnings!);
    }

    public static TheoryData<string, EmailTestRequest> InvalidTestRequests => new()
    {
        { "no recipients", new EmailTestRequest { TemplateId = "1" } },
        { "empty recipients", new EmailTestRequest { TemplateId = "1", To = Array.Empty<string>() } },
        { "six recipients", new EmailTestRequest { TemplateId = "1", To = new[] { "a@x.io", "b@x.io", "c@x.io", "d@x.io", "e@x.io", "f@x.io" } } },
        { "not an address", new EmailTestRequest { TemplateId = "1", To = new[] { "me" } } },
        { "blank address", new EmailTestRequest { TemplateId = "1", To = new[] { "me@acme.com", " " } } },
        { "two addresses in one entry", new EmailTestRequest { TemplateId = "1", To = new[] { "a@x.io,b@x.io" } } },
        { "no source", new EmailTestRequest { To = new[] { "me@acme.com" } } },
        { "two sources", new EmailTestRequest { TemplateId = "1", BroadcastId = "2", To = new[] { "me@acme.com" } } }
    };

    [Theory]
    [MemberData(nameof(InvalidTestRequests))]
    public async Task Test_send_rejects_requests_that_break_the_documented_rules(string rule, EmailTestRequest request)
    {
        var (bento, service) = Create();

        var error = await Assert.ThrowsAsync<ArgumentException>(() => service.SendTestEmailAsync(request));

        Assert.False(string.IsNullOrEmpty(error.Message), rule);
        Assert.Empty(bento.Requests);
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.SendTestEmailAsync(null!));
    }

    [Fact]
    public async Task Test_send_accepts_five_recipients()
    {
        var (bento, service) = Create(TestSendJson);

        await service.SendTestEmailAsync<JsonElement>(new EmailTestRequest
        {
            TemplateId = "1",
            To = new[] { "a@x.io", "b@x.io", "c@x.io", "d@x.io", "e@x.io" }
        });

        Assert.Equal(5, bento.Last.Json.GetProperty("to").GetArrayLength());
    }

    [Fact]
    public async Task Typed_methods_throw_bento_exception_on_errors()
    {
        var (_, missing) = Create("""{"error":"Template not found"}""", HttpStatusCode.NotFound);
        var notFound = await Assert.ThrowsAsync<BentoException>(() => missing.GetTemplateAsync("404"));
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Contains("Template not found", notFound.Message);
        await Assert.ThrowsAsync<BentoException>(() => missing.UpdateTemplateAsync("404", new EmailTemplateUpdate { Html = "<p/>" }));

        var (_, unprocessable) = Create("""{"error":"This email has Liquid errors","errors":[{"field":"html","line":2,"message":"x"}]}""",
            (HttpStatusCode)422);
        var liquid = await Assert.ThrowsAsync<BentoException>(() =>
            unprocessable.SendTestEmailAsync(new EmailTestRequest { TemplateId = "1", To = new[] { "me@acme.com" } }));
        Assert.Equal((HttpStatusCode)422, liquid.StatusCode);
        Assert.Contains("Liquid errors", liquid.Message);
        await Assert.ThrowsAsync<BentoException>(() => unprocessable.RenderEmailAsync(new EmailRenderRequest { TemplateId = "1" }));

        var (_, limited) = Create("""{"error":"Daily preview limit reached"}""", (HttpStatusCode)429);
        var overLimit = await Assert.ThrowsAsync<BentoException>(() =>
            limited.SendTestEmailAsync(new EmailTestRequest { TemplateId = "1", To = new[] { "me@acme.com" } }));
        Assert.Equal((HttpStatusCode)429, overLimit.StatusCode);

        var (_, empty) = Create("""{"data":null}""");
        await Assert.ThrowsAsync<BentoException>(() => empty.RenderEmailAsync(new EmailRenderRequest { TemplateId = "1" }));
    }

    [Fact]
    public async Task Generic_methods_return_failures_instead_of_throwing()
    {
        var (_, service) = Create("""{"error":"Template not found"}""", HttpStatusCode.NotFound);

        var response = await service.RenderEmailAsync<JsonElement>(new EmailRenderRequest { TemplateId = "1" });

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Template not found", response.Error);
    }
}
