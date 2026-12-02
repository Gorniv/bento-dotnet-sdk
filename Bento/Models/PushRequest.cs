using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Bento.Models;

/// <summary>Device platforms of the Push API.</summary>
public static class PushPlatforms
{
    public const string Ios = "ios";
    public const string Android = "android";
    public const string Web = "web";

    internal static readonly string[] Values = { Ios, Android, Web };
}

/// <summary>
/// Notification permission of a device. A device receives pushes only while its permission is <see cref="Granted"/> or
/// <see cref="Provisional"/>.
/// </summary>
public static class PushPermissions
{
    public const string Granted = "granted";
    public const string Provisional = "provisional";
    public const string Denied = "denied";
    public const string NotDetermined = "not_determined";
    public const string Unknown = "unknown";

    internal static readonly string[] Values = { Granted, Provisional, Denied, NotDetermined, Unknown };
}

/// <summary>Delivery priority of a push.</summary>
public static class PushPriorities
{
    /// <summary>The default.</summary>
    public const string High = "high";
    public const string Normal = "normal";

    internal static readonly string[] Values = { High, Normal };
}

/// <summary>Which of the subscriber's devices a push goes to.</summary>
public static class PushDeviceTargets
{
    /// <summary>The default: the most recently used device.</summary>
    public const string LastUsed = "last_used";

    /// <summary>Up to 100 of the most recently used devices.</summary>
    public const string All = "all";

    internal static readonly string[] Values = { LastUsed, All };
}

/// <summary>
/// Body of <c>POST /v1/push/devices</c>: registers a device, or updates it when it is already known, so repeat calls are safe.
/// Send one subscriber selector (<see cref="Email"/>, <see cref="Uuid"/> or <see cref="VisitorId"/>; when several are sent,
/// visitor_id wins, then email, then uuid). Apps send <see cref="InstallationId"/> and <see cref="Token"/>; web devices
/// (<see cref="Platform"/> <c>web</c>) send <see cref="Subscription"/> instead.
/// </summary>
public record PushDeviceRequest
{
    /// <summary>Subscriber email; Bento adds the subscriber when the email is new.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Your stable id for the person (up to 255 letters, numbers and <c>_ . : -</c>); Bento adds the subscriber when it is new.</summary>
    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }

    /// <summary>Bento subscriber id (prefixed id or number); the subscriber must already exist on the site.</summary>
    [JsonPropertyName("visitor_id")]
    public string? VisitorId { get; init; }

    /// <summary>Required. Id of the APNs, FCM or web push credential saved in Bento.</summary>
    [JsonPropertyName("credential_id")]
    public long? CredentialId { get; init; }

    /// <summary>Required for app devices: a stable id your app creates once per install (up to 255 characters). Not used for web.</summary>
    [JsonPropertyName("installation_id")]
    public string? InstallationId { get; init; }

    /// <summary>Required for app devices: the APNs device token as hex, or the FCM registration token. Not used for web.</summary>
    [JsonPropertyName("token")]
    public string? Token { get; init; }

    /// <summary>Required. <c>ios</c>, <c>android</c> or <c>web</c> (see <see cref="PushPlatforms"/>).</summary>
    [JsonPropertyName("platform")]
    public string? Platform { get; init; }

    /// <summary>
    /// Required. <c>granted</c>, <c>provisional</c>, <c>denied</c>, <c>not_determined</c> or <c>unknown</c>
    /// (see <see cref="PushPermissions"/>).
    /// </summary>
    [JsonPropertyName("permission")]
    public string? Permission { get; init; }

    /// <summary>Optional app version, such as <c>2.4.0</c>.</summary>
    [JsonPropertyName("app_version")]
    public string? AppVersion { get; init; }

    /// <summary>Optional OS version, such as <c>18.1</c>.</summary>
    [JsonPropertyName("os_version")]
    public string? OsVersion { get; init; }

    /// <summary>Optional device locale, such as <c>en-US</c>.</summary>
    [JsonPropertyName("locale")]
    public string? Locale { get; init; }

    /// <summary>Optional IANA time zone, such as <c>America/New_York</c>.</summary>
    [JsonPropertyName("timezone")]
    public string? Timezone { get; init; }

    /// <summary>Optional time the app was last used; defaults to now and can't be in the future. Bento sends to the latest device.</summary>
    [JsonPropertyName("last_seen_at")]
    public DateTimeOffset? LastSeenAt { get; init; }

    /// <summary>Required for web devices: the browser's <c>PushSubscription</c>. Bento identifies a web device by its endpoint.</summary>
    [JsonPropertyName("subscription")]
    public PushWebSubscription? Subscription { get; init; }

    /// <summary>Optional browser name for web devices, up to 64 characters.</summary>
    [JsonPropertyName("browser")]
    public string? Browser { get; init; }

    /// <summary>Optional operating system name for web devices, up to 64 characters.</summary>
    [JsonPropertyName("os")]
    public string? Os { get; init; }

    /// <summary>Optional website origin for web devices, such as <c>https://example.com</c>.</summary>
    [JsonPropertyName("origin")]
    public string? Origin { get; init; }

    /// <summary>Checks the documented required fields and limits.</summary>
    /// <exception cref="ArgumentException">A required field is missing or a value breaks a documented rule.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(Uuid) && string.IsNullOrWhiteSpace(VisitorId))
            throw new ArgumentException("Send a subscriber selector: email, uuid or visitor_id.", nameof(Email));
        PushValues.MaxLength(Uuid, 255, nameof(Uuid));
        if (CredentialId == null) throw new ArgumentException("Credential id is required.", nameof(CredentialId));
        PushValues.OneOf(Platform, PushPlatforms.Values, nameof(Platform), required: true);
        PushValues.OneOf(Permission, PushPermissions.Values, nameof(Permission), required: true);

        if (Platform == PushPlatforms.Web)
        {
            if (Subscription == null) throw new ArgumentException("Web devices need a subscription with an endpoint and keys.", nameof(Subscription));
            Subscription.Validate();
        }
        else
        {
            if (string.IsNullOrWhiteSpace(InstallationId)) throw new ArgumentException("Installation id is required for app devices.", nameof(InstallationId));
            if (string.IsNullOrWhiteSpace(Token)) throw new ArgumentException("Token is required for app devices.", nameof(Token));
        }

        PushValues.MaxLength(InstallationId, 255, nameof(InstallationId));
        PushValues.MaxLength(Browser, 64, nameof(Browser));
        PushValues.MaxLength(Os, 64, nameof(Os));
    }
}

/// <summary>A browser's <c>PushSubscription</c>, as <c>subscription.toJSON()</c> gives it.</summary>
public record PushWebSubscription
{
    /// <summary>Required. The push service URL (https, on a known push service).</summary>
    [JsonPropertyName("endpoint")]
    public string? Endpoint { get; init; }

    /// <summary>Required. The subscription keys.</summary>
    [JsonPropertyName("keys")]
    public PushWebSubscriptionKeys? Keys { get; init; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Endpoint)) throw new ArgumentException("Subscription endpoint is required.", nameof(Endpoint));
        if (Keys == null || string.IsNullOrWhiteSpace(Keys.P256dh) || string.IsNullOrWhiteSpace(Keys.Auth))
            throw new ArgumentException("Subscription keys p256dh and auth are required.", nameof(Keys));
    }
}

/// <summary>Keys of a browser push subscription, base64url encoded.</summary>
public record PushWebSubscriptionKeys
{
    /// <summary>The P-256 public key.</summary>
    [JsonPropertyName("p256dh")]
    public string? P256dh { get; init; }

    /// <summary>The 16-byte auth secret.</summary>
    [JsonPropertyName("auth")]
    public string? Auth { get; init; }
}

/// <summary>
/// Body of <c>POST /v1/push/send</c>: one push to one subscriber who is already in Bento. Send one subscriber selector
/// (<see cref="VisitorId"/>, <see cref="Uuid"/> or <see cref="Email"/>; when several are sent, visitor_id wins, then uuid, then
/// email). Text fields support Liquid personalization and can be up to 4,096 characters before rendering.
/// </summary>
public record PushSendRequest
{
    /// <summary>Bento subscriber id (prefixed id or number).</summary>
    [JsonPropertyName("visitor_id")]
    public string? VisitorId { get; init; }

    /// <summary>Your stable id for the subscriber.</summary>
    [JsonPropertyName("uuid")]
    public string? Uuid { get; init; }

    /// <summary>Subscriber email.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Required. Title, up to 200 characters after personalization.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>Required. Body, up to 2,000 characters after personalization.</summary>
    [JsonPropertyName("body")]
    public string? Body { get; init; }

    /// <summary>Optional subtitle shown under the title on iOS, up to 200 characters.</summary>
    [JsonPropertyName("subtitle")]
    public string? Subtitle { get; init; }

    /// <summary>Optional deep link or web page opened on tap, up to 2,048 characters.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    /// <summary>Optional https image URL, up to 2,048 characters.</summary>
    [JsonPropertyName("image_url")]
    public string? ImageUrl { get; init; }

    /// <summary>Optional buttons, up to 3, with unique ids.</summary>
    [JsonPropertyName("actions")]
    public IList<PushAction>? Actions { get; init; }

    /// <summary>
    /// Optional custom data delivered with the notification: up to 50 keys with text values. Keys can't start with
    /// <c>bento_</c>, <c>google</c> or <c>gcm</c>, and some names (<c>aps</c>, <c>data</c>, <c>token</c>, …) are reserved.
    /// </summary>
    [JsonPropertyName("data")]
    public IDictionary<string, string>? Data { get; init; }

    /// <summary>Optional group key: a newer push replaces an older one. 1 to 64 letters, numbers and <c>. _ : -</c>.</summary>
    [JsonPropertyName("collapse_key")]
    public string? CollapseKey { get; init; }

    /// <summary>Optional delivery window in seconds; defaults to 86400, values outside 60 to 2419200 are moved to the nearest limit.</summary>
    [JsonPropertyName("ttl_seconds")]
    public int? TtlSeconds { get; init; }

    /// <summary>Optional <c>high</c> (default) or <c>normal</c> (see <see cref="PushPriorities"/>).</summary>
    [JsonPropertyName("priority")]
    public string? Priority { get; init; }

    /// <summary>Optional <c>last_used</c> (default) or <c>all</c> (see <see cref="PushDeviceTargets"/>).</summary>
    [JsonPropertyName("device_target")]
    public string? DeviceTarget { get; init; }

    /// <summary>Optional per-platform changes.</summary>
    [JsonPropertyName("platform_overrides")]
    public PushPlatformOverrides? PlatformOverrides { get; init; }

    /// <summary>
    /// Optional key that makes retries safe: up to 200 letters, numbers and <c>_ . : -</c>. A repeat with a used key answers
    /// <c>duplicate</c> and sends nothing.
    /// </summary>
    [JsonPropertyName("idempotency_key")]
    public string? IdempotencyKey { get; init; }

    /// <summary>Checks the documented required fields and the limits that do not depend on personalization.</summary>
    /// <exception cref="ArgumentException">A required field is missing or a value breaks a documented rule.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(VisitorId) && string.IsNullOrWhiteSpace(Uuid) && string.IsNullOrWhiteSpace(Email))
            throw new ArgumentException("Send a subscriber selector: visitor_id, uuid or email.", nameof(Email));
        if (string.IsNullOrWhiteSpace(Title)) throw new ArgumentException("Title is required.", nameof(Title));
        if (string.IsNullOrWhiteSpace(Body)) throw new ArgumentException("Body is required.", nameof(Body));
        PushValues.MaxLength(Title, PushValues.MaxTextLength, nameof(Title));
        PushValues.MaxLength(Body, PushValues.MaxTextLength, nameof(Body));
        PushValues.MaxLength(Subtitle, PushValues.MaxTextLength, nameof(Subtitle));

        if (Actions != null)
        {
            if (Actions.Count > 3) throw new ArgumentException("A push can have up to 3 actions.", nameof(Actions));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var action in Actions)
            {
                if (action == null) throw new ArgumentException("Actions can't contain null.", nameof(Actions));
                action.Validate();
                if (!ids.Add(action.Id!)) throw new ArgumentException($"Action id '{action.Id}' is used twice.", nameof(Actions));
            }
        }

        if (Data != null && Data.Count > 50) throw new ArgumentException("Data can have up to 50 keys.", nameof(Data));
        if (CollapseKey != null && (CollapseKey.Length == 0 || CollapseKey.Length > 64))
            throw new ArgumentException("Collapse key must be 1 to 64 characters.", nameof(CollapseKey));
        if (IdempotencyKey != null && (IdempotencyKey.Length == 0 || IdempotencyKey.Length > 200))
            throw new ArgumentException("Idempotency key must be 1 to 200 characters.", nameof(IdempotencyKey));
        PushValues.OneOf(Priority, PushPriorities.Values, nameof(Priority), required: false);
        PushValues.OneOf(DeviceTarget, PushDeviceTargets.Values, nameof(DeviceTarget), required: false);
    }
}

/// <summary>A notification button.</summary>
public record PushAction
{
    /// <summary>Required. 1 to 64 letters, numbers, <c>-</c> or <c>_</c>, unique in the list; reported back as the open's action id.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    /// <summary>Required. Button title, up to 40 characters.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    /// <summary>Optional URL opened when the button is tapped.</summary>
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id) || Id!.Length > 64) throw new ArgumentException("Action id must be 1 to 64 characters.", nameof(Id));
        if (string.IsNullOrWhiteSpace(Title)) throw new ArgumentException("Action title is required.", nameof(Title));
    }
}

/// <summary>
/// Per-platform changes of a push. All three accept <c>title</c>, <c>body</c>, <c>image_url</c> and <c>url</c>. iOS also accepts
/// <c>subtitle</c>, <c>sound</c>, <c>badge</c>, <c>interruption_level</c>, <c>relevance_score</c>, <c>thread_id</c>,
/// <c>category</c> and <c>mutable_content</c>; Android <c>channel_id</c>, <c>small_icon</c>, <c>color</c>, <c>sound</c>,
/// <c>priority</c>, <c>visibility</c>, <c>tag</c>, <c>sticky</c> and <c>style</c> (<c>big_picture</c> or <c>big_text</c>);
/// web <c>icon</c>, <c>badge</c>, <c>require_interaction</c> and <c>actions</c>.
/// </summary>
public record PushPlatformOverrides
{
    /// <summary>iOS changes, keyed by the Bento field name.</summary>
    [JsonPropertyName("ios")]
    public IDictionary<string, object?>? Ios { get; init; }

    /// <summary>Android changes, keyed by the Bento field name.</summary>
    [JsonPropertyName("android")]
    public IDictionary<string, object?>? Android { get; init; }

    /// <summary>Web changes, keyed by the Bento field name.</summary>
    [JsonPropertyName("web")]
    public IDictionary<string, object?>? Web { get; init; }
}

internal static class PushValues
{
    /// <summary>Text fields of a push can be up to 4,096 characters before Liquid rendering.</summary>
    internal const int MaxTextLength = 4096;

    internal static void OneOf(string? value, string[] allowed, string name, bool required)
    {
        if (value == null && !required) return;
        if (value == null || Array.IndexOf(allowed, value) < 0)
            throw new ArgumentException($"{name} must be one of: {string.Join(", ", allowed)}.", name);
    }

    internal static void MaxLength(string? value, int max, string name)
    {
        if (value != null && value.Length > max) throw new ArgumentException($"{name} can be up to {max} characters.", name);
    }
}
