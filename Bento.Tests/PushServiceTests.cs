using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Bento.Models;
using Bento.Services;
using Xunit;

namespace Bento.Tests;

public sealed class PushServiceTests
{
    // Response examples copied from https://bentonow.com/docs/push_api.
    private const string DeviceJson = """
        {
          "device": {
            "id": 91,
            "bento_visitor_id": 48213,
            "credential_id": 3,
            "provider": "apns",
            "platform": "ios",
            "installation_id": "9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40",
            "status": "active",
            "permission": "granted",
            "eligible": true,
            "app_version": "2.4.0",
            "os_version": "18.1",
            "locale": "en-US",
            "timezone": "America/New_York",
            "browser": null,
            "os": null,
            "origin": null,
            "last_seen_at": "2026-10-05T04:10:00.000Z",
            "created_at": "2026-10-05T04:10:01.000Z",
            "updated_at": "2026-10-05T04:10:01.000Z"
          },
          "created": true
        }
        """;

    private const string QueuedJson = """
        { "send": { "source_key": "api:1024:order-1842-shipped", "status": "queued", "delivery_ids": [5512, 5513] } }
        """;

    private const string DuplicateJson = """
        { "send": { "source_key": "api:1024:order-1842-shipped", "status": "duplicate" } }
        """;

    private const string SkippedJson = """
        { "send": { "source_key": "api:1024:order-1842-shipped", "status": "skipped", "skipped_reason": "no_eligible_devices", "delivery_ids": [] } }
        """;

    private const string ValidationErrorJson = """
        {
          "error": "Validation failed",
          "details": {
            "actions.0.title": ["is too long (maximum is 40 characters)"],
            "data": ["key bento_order is reserved"]
          }
        }
        """;

    private const string WebConfigJson = """
        { "web": [ { "credential_id": 7, "bundle_id": "https://example.com", "public_key": "YOUR_VAPID_PUBLIC_KEY", "status": "valid" } ] }
        """;

    private static BentoPushService Service(FakeBento bento) => new(bento.Client());

    private static void AssertJson(string expected, string? actual)
    {
        var expectedNode = JsonNode.Parse(expected);
        var actualNode = JsonNode.Parse(actual ?? "null");
        Assert.True(JsonNode.DeepEquals(expectedNode, actualNode), $"Expected {expectedNode?.ToJsonString()}, got {actualNode?.ToJsonString()}");
    }

    private static PushDeviceRequest IosDevice() => new()
    {
        Email = "customer@example.com",
        CredentialId = 3,
        InstallationId = "9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40",
        Token = "APNS_DEVICE_TOKEN_AS_HEX",
        Platform = PushPlatforms.Ios,
        Permission = PushPermissions.Granted
    };

    private static PushDeviceRequest WebDevice() => new()
    {
        Email = "customer@example.com",
        CredentialId = 7,
        Platform = PushPlatforms.Web,
        Permission = PushPermissions.Granted,
        Browser = "Chrome",
        Subscription = new PushWebSubscription
        {
            Endpoint = "https://fcm.googleapis.com/fcm/send/dXZ1bmt...",
            Keys = new PushWebSubscriptionKeys { P256dh = "BROWSER_P256DH_KEY", Auth = "BROWSER_AUTH_SECRET" }
        }
    };

    private static PushSendRequest Push() => new() { Email = "customer@example.com", Title = "Hi", Body = "Hello" };

    [Fact]
    public void Constructor_requires_a_client()
    {
        Assert.Throws<ArgumentNullException>(() => new BentoPushService(null!));
    }

    [Fact]
    public async Task Register_device_posts_top_level_fields_and_parses_the_device()
    {
        var bento = new FakeBento().Returns(DeviceJson);

        var result = await Service(bento).RegisterDeviceAsync(IosDevice() with
        {
            AppVersion = "2.4.0",
            OsVersion = "18.1",
            Locale = "en-US",
            Timezone = "America/New_York",
            LastSeenAt = new DateTimeOffset(2026, 10, 5, 4, 10, 0, TimeSpan.Zero)
        });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("push/devices?site_uuid=site-1", bento.Last.Path);
        AssertJson("""
            {
              "email": "customer@example.com",
              "credential_id": 3,
              "installation_id": "9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40",
              "token": "APNS_DEVICE_TOKEN_AS_HEX",
              "platform": "ios",
              "permission": "granted",
              "app_version": "2.4.0",
              "os_version": "18.1",
              "locale": "en-US",
              "timezone": "America/New_York",
              "last_seen_at": "2026-10-05T04:10:00+00:00",
              "site_uuid": "site-1"
            }
            """, bento.Last.Body);

        Assert.True(result.Created);
        var device = result.Device!;
        Assert.Equal("91", device.Id);
        Assert.Equal("48213", device.BentoVisitorId);
        Assert.Equal(3, device.CredentialId);
        Assert.Equal("apns", device.Provider);
        Assert.Equal("ios", device.Platform);
        Assert.Equal("9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40", device.InstallationId);
        Assert.Equal("active", device.Status);
        Assert.Equal("granted", device.Permission);
        Assert.True(device.Eligible);
        Assert.Equal("2.4.0", device.AppVersion);
        Assert.Null(device.Browser);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 4, 10, 0, TimeSpan.Zero), device.LastSeenAt);
        Assert.Equal(new DateTimeOffset(2026, 10, 5, 4, 10, 1, TimeSpan.Zero), device.UpdatedAt);
    }

    [Fact]
    public async Task Register_web_device_sends_the_subscription_instead_of_installation_and_token()
    {
        var bento = new FakeBento().Returns(DeviceJson);

        await Service(bento).RegisterDeviceAsync<JsonElement>(WebDevice());

        AssertJson("""
            {
              "email": "customer@example.com",
              "credential_id": 7,
              "platform": "web",
              "permission": "granted",
              "browser": "Chrome",
              "subscription": {
                "endpoint": "https://fcm.googleapis.com/fcm/send/dXZ1bmt...",
                "keys": { "p256dh": "BROWSER_P256DH_KEY", "auth": "BROWSER_AUTH_SECRET" }
              },
              "site_uuid": "site-1"
            }
            """, bento.Last.Body);
    }

    public static TheoryData<PushDeviceRequest> InvalidDevices() => new()
    {
        IosDevice() with { Email = null },
        IosDevice() with { CredentialId = null },
        IosDevice() with { Platform = null },
        IosDevice() with { Platform = "windows" },
        IosDevice() with { Permission = null },
        IosDevice() with { Permission = "allowed" },
        IosDevice() with { Token = null },
        IosDevice() with { InstallationId = " " },
        IosDevice() with { InstallationId = new string('i', 256) },
        IosDevice() with { Email = null, Uuid = new string('u', 256) },
        WebDevice() with { Subscription = null },
        WebDevice() with { Subscription = new PushWebSubscription { Endpoint = "https://push.example" } },
        WebDevice() with { Subscription = WebDevice().Subscription! with { Endpoint = "" } },
        WebDevice() with { Browser = new string('b', 65) }
    };

    [Theory]
    [MemberData(nameof(InvalidDevices))]
    public async Task Register_device_checks_documented_rules(PushDeviceRequest device)
    {
        var bento = new FakeBento();

        await Assert.ThrowsAsync<ArgumentException>(() => Service(bento).RegisterDeviceAsync(device));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Register_device_accepts_uuid_or_visitor_id_as_selector()
    {
        var bento = new FakeBento().Returns(DeviceJson);
        var push = Service(bento);

        await push.RegisterDeviceAsync(IosDevice() with { Email = null, Uuid = "user_42" });
        Assert.Equal("user_42", bento.Last.Json.GetProperty("uuid").GetString());
        Assert.False(bento.Last.Json.TryGetProperty("email", out _));

        await push.RegisterDeviceAsync(IosDevice() with { Email = null, VisitorId = "48213" });
        Assert.Equal("48213", bento.Last.Json.GetProperty("visitor_id").GetString());
    }

    [Fact]
    public async Task Register_device_throws_bento_exception_on_failure()
    {
        var bento = new FakeBento().Returns("""{"error":"Check the subscriber's email address or uuid."}""", HttpStatusCode.UnprocessableEntity);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).RegisterDeviceAsync(IosDevice()));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
        Assert.Contains("Check the subscriber's email address or uuid.", error.Message);
    }

    [Fact]
    public async Task Remove_device_sends_delete_with_a_json_body_and_accepts_204()
    {
        var bento = new FakeBento().Returns("", HttpStatusCode.NoContent);
        var push = Service(bento);

        await push.RemoveDeviceAsync(3, "9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40");

        Assert.Equal(HttpMethod.Delete, bento.Last.Method);
        Assert.Equal("push/devices?site_uuid=site-1", bento.Last.Path);
        AssertJson("""{"credential_id":3,"installation_id":"9F2C6E1A-4B7D-4E5A-9C3B-2D8F1A6E7B40","site_uuid":"site-1"}""", bento.Last.Body);

        var response = await push.RemoveDeviceAsync<JsonElement>(7, endpoint: "https://fcm.googleapis.com/fcm/send/dXZ1bmt...");
        Assert.True(response.Success);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertJson("""{"credential_id":7,"endpoint":"https://fcm.googleapis.com/fcm/send/dXZ1bmt...","site_uuid":"site-1"}""", bento.Last.Body);
    }

    [Fact]
    public async Task Remove_device_needs_installation_id_or_endpoint()
    {
        var bento = new FakeBento();

        await Assert.ThrowsAsync<ArgumentException>(() => Service(bento).RemoveDeviceAsync(3));
        await Assert.ThrowsAsync<ArgumentException>(() => Service(bento).RemoveDeviceAsync(3, " ", ""));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Remove_device_throws_bento_exception_when_not_found()
    {
        var bento = new FakeBento().Returns("""{"error":"Not found."}""", HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).RemoveDeviceAsync(3, "missing"));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task Send_posts_the_documented_example_and_parses_a_queued_answer()
    {
        var bento = new FakeBento().Returns(QueuedJson, HttpStatusCode.Accepted);

        var result = await Service(bento).SendAsync(new PushSendRequest
        {
            Email = "customer@example.com",
            IdempotencyKey = "order-1842-shipped",
            Title = "Your order has shipped",
            Body = "Hi {{ visitor.first_name | default: \"there\" }}, order #1842 is on its way.",
            Url = "https://example.com/orders/1842",
            ImageUrl = "https://example.com/images/parcel.png",
            Actions = new List<PushAction>
            {
                new() { Id = "track", Title = "Track order", Url = "https://example.com/orders/1842/track" }
            },
            Data = new Dictionary<string, string> { ["order_id"] = "1842" },
            CollapseKey = "order-1842",
            TtlSeconds = 3600,
            Priority = PushPriorities.High,
            DeviceTarget = PushDeviceTargets.All,
            PlatformOverrides = new PushPlatformOverrides
            {
                Ios = new Dictionary<string, object?> { ["interruption_level"] = "time-sensitive", ["thread_id"] = "orders" },
                Android = new Dictionary<string, object?> { ["channel_id"] = "orders", ["style"] = "big_text" },
                Web = new Dictionary<string, object?> { ["require_interaction"] = true }
            }
        });

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("push/send?site_uuid=site-1", bento.Last.Path);
        AssertJson("""
            {
              "email": "customer@example.com",
              "idempotency_key": "order-1842-shipped",
              "title": "Your order has shipped",
              "body": "Hi {{ visitor.first_name | default: \"there\" }}, order #1842 is on its way.",
              "url": "https://example.com/orders/1842",
              "image_url": "https://example.com/images/parcel.png",
              "actions": [
                { "id": "track", "title": "Track order", "url": "https://example.com/orders/1842/track" }
              ],
              "data": { "order_id": "1842" },
              "collapse_key": "order-1842",
              "ttl_seconds": 3600,
              "priority": "high",
              "device_target": "all",
              "platform_overrides": {
                "ios": { "interruption_level": "time-sensitive", "thread_id": "orders" },
                "android": { "channel_id": "orders", "style": "big_text" },
                "web": { "require_interaction": true }
              },
              "site_uuid": "site-1"
            }
            """, bento.Last.Body);

        Assert.Equal(PushSendStatuses.Queued, result.Status);
        Assert.Equal("api:1024:order-1842-shipped", result.SourceKey);
        Assert.Equal(new[] { "5512", "5513" }, result.DeliveryIds);
        Assert.Null(result.SkippedReason);
    }

    [Fact]
    public async Task Send_parses_duplicate_and_skipped_answers()
    {
        var bento = new FakeBento().Returns(DuplicateJson).Returns(SkippedJson);
        var push = Service(bento);

        var duplicate = await push.SendAsync(Push());
        Assert.Equal(PushSendStatuses.Duplicate, duplicate.Status);
        Assert.Null(duplicate.DeliveryIds);

        var skipped = await push.SendAsync(Push());
        Assert.Equal(PushSendStatuses.Skipped, skipped.Status);
        Assert.Equal("no_eligible_devices", skipped.SkippedReason);
        Assert.Empty(skipped.DeliveryIds!);
    }

    [Fact]
    public async Task Send_leaves_out_unset_options()
    {
        var bento = new FakeBento().Returns(QueuedJson, HttpStatusCode.Accepted);

        await Service(bento).SendAsync<JsonElement>(new PushSendRequest { VisitorId = "48213", Title = "Hi", Body = "Hello" });

        AssertJson("""{"visitor_id":"48213","title":"Hi","body":"Hello","site_uuid":"site-1"}""", bento.Last.Body);
    }

    private static PushAction Action(string id) => new() { Id = id, Title = "Open" };

    public static TheoryData<PushSendRequest> InvalidPushes() => new()
    {
        Push() with { Email = null },
        Push() with { Title = " " },
        Push() with { Body = null },
        Push() with { Title = new string('t', 4097) },
        Push() with { Actions = new List<PushAction> { Action("a"), Action("b"), Action("c"), Action("d") } },
        Push() with { Actions = new List<PushAction> { Action("a"), Action("a") } },
        Push() with { Actions = new List<PushAction> { Action(new string('a', 65)) } },
        Push() with { Actions = new List<PushAction> { new() { Id = "a" } } },
        Push() with { Data = Enumerable.Range(0, 51).ToDictionary(i => "k" + i, i => "v") },
        Push() with { CollapseKey = new string('c', 65) },
        Push() with { IdempotencyKey = new string('k', 201) },
        Push() with { Priority = "urgent" },
        Push() with { DeviceTarget = "first" }
    };

    [Theory]
    [MemberData(nameof(InvalidPushes))]
    public async Task Send_checks_documented_rules(PushSendRequest push)
    {
        var bento = new FakeBento();

        await Assert.ThrowsAsync<ArgumentException>(() => Service(bento).SendAsync(push));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Send_accepts_three_actions_and_fifty_data_keys()
    {
        var bento = new FakeBento().Returns(QueuedJson, HttpStatusCode.Accepted);

        await Service(bento).SendAsync(Push() with
        {
            Actions = new List<PushAction> { Action("a"), Action("b"), Action("c") },
            Data = Enumerable.Range(0, 50).ToDictionary(i => "k" + i, i => "v")
        });

        Assert.Equal(3, bento.Last.Json.GetProperty("actions").GetArrayLength());
    }

    [Fact]
    public async Task Send_throws_bento_exception_with_validation_details()
    {
        var bento = new FakeBento().Returns(ValidationErrorJson, HttpStatusCode.UnprocessableEntity);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).SendAsync(Push()));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, error.StatusCode);
        Assert.Contains("Send push", error.Message);
        Assert.Contains("actions.0.title", error.Message);
    }

    [Fact]
    public async Task Send_throws_when_the_answer_has_no_send_object()
    {
        var bento = new FakeBento().Returns("{}", HttpStatusCode.Accepted);

        await Assert.ThrowsAsync<BentoException>(() => Service(bento).SendAsync(Push()));
    }

    [Fact]
    public async Task Send_without_chat_on_the_plan_is_a_403_failure()
    {
        var bento = new FakeBento().Returns("""{"error":"Your plan doesn't include Bento Chat. Add Chat to your plan in Bento to use it."}""",
            HttpStatusCode.Forbidden);

        var response = await Service(bento).SendAsync<JsonElement>(Push());

        Assert.False(response.Success);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Bento Chat", response.Error);
    }

    [Fact]
    public async Task Report_open_posts_the_token_and_parses_first_open()
    {
        var bento = new FakeBento().Returns("""{ "open": { "first_open": true } }""");
        var push = Service(bento);

        var open = await push.ReportOpenAsync("OPEN_TOKEN_FROM_NOTIFICATION", new DateTimeOffset(2026, 10, 5, 4, 12, 30, TimeSpan.Zero), "track");

        Assert.Equal(HttpMethod.Post, bento.Last.Method);
        Assert.Equal("push/opens?site_uuid=site-1", bento.Last.Path);
        AssertJson("""
            {"open_token":"OPEN_TOKEN_FROM_NOTIFICATION","opened_at":"2026-10-05T04:12:30+00:00","action_id":"track","site_uuid":"site-1"}
            """, bento.Last.Body);
        Assert.True(open.FirstOpen);

        await push.ReportOpenAsync<JsonElement>("OPEN_TOKEN_FROM_NOTIFICATION");
        AssertJson("""{"open_token":"OPEN_TOKEN_FROM_NOTIFICATION","site_uuid":"site-1"}""", bento.Last.Body);
    }

    [Fact]
    public async Task Report_open_checks_token_and_action_id()
    {
        var bento = new FakeBento();
        var push = Service(bento);

        await Assert.ThrowsAsync<ArgumentNullException>(() => push.ReportOpenAsync(null!));
        await Assert.ThrowsAsync<ArgumentException>(() => push.ReportOpenAsync(" "));
        await Assert.ThrowsAsync<ArgumentException>(() => push.ReportOpenAsync("token", actionId: new string('a', 65)));
        Assert.Empty(bento.Requests);
    }

    [Fact]
    public async Task Report_open_throws_bento_exception_for_unknown_token()
    {
        var bento = new FakeBento().Returns("""{"error":"Not found."}""", HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).ReportOpenAsync("bad"));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task Web_config_parses_credentials()
    {
        var bento = new FakeBento().Returns(WebConfigJson);

        var config = await Service(bento).GetWebConfigAsync();

        Assert.Equal(HttpMethod.Get, bento.Last.Method);
        Assert.Equal("push/web/config?site_uuid=site-1", bento.Last.Path);
        Assert.Null(bento.Last.Body);
        var credential = Assert.Single(config.Web!);
        Assert.Equal(7, credential.CredentialId);
        Assert.Equal("https://example.com", credential.BundleId);
        Assert.Equal("YOUR_VAPID_PUBLIC_KEY", credential.PublicKey);
        Assert.Equal("valid", credential.Status);
    }

    [Fact]
    public async Task Web_config_throws_bento_exception_on_failure()
    {
        var bento = new FakeBento().Returns(
            """{"error":"Your account needs approval before you can use Bento Chat. Request approval in Bento to continue."}""",
            HttpStatusCode.Forbidden);

        var error = await Assert.ThrowsAsync<BentoException>(() => Service(bento).GetWebConfigAsync());

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        Assert.Contains("needs approval", error.Message);
    }
}
