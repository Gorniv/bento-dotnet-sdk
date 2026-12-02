using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Bento.Extensions;

namespace Bento.Models;

/// <summary>Statuses of <see cref="PushSendResult.Status"/>.</summary>
public static class PushSendStatuses
{
    /// <summary>Deliveries were created (HTTP 202).</summary>
    public const string Queued = "queued";

    /// <summary>The idempotency key was already used; nothing was sent (HTTP 200).</summary>
    public const string Duplicate = "duplicate";

    /// <summary>Nothing could be sent, see <see cref="PushSendResult.SkippedReason"/> (HTTP 200).</summary>
    public const string Skipped = "skipped";
}

/// <summary>Answer of <c>POST /v1/push/devices</c>: the device and whether this call created it.</summary>
public record PushDeviceRegistration
{
    /// <summary>The registered device; may be null.</summary>
    [JsonPropertyName("device")]
    public PushDevice? Device { get; init; }

    /// <summary>True when this call added the device, false when it updated one.</summary>
    [JsonPropertyName("created")]
    public bool Created { get; init; }
}

/// <summary>A push device registered in Bento.</summary>
public record PushDevice
{
    /// <summary>Bento device id.</summary>
    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Id { get; init; }

    /// <summary>Id of the subscriber the device belongs to; may be null.</summary>
    [JsonPropertyName("bento_visitor_id")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? BentoVisitorId { get; init; }

    /// <summary>Credential the device was registered with; may be null.</summary>
    [JsonPropertyName("credential_id")]
    public long? CredentialId { get; init; }

    /// <summary><c>apns</c>, <c>fcm</c> or <c>web</c>, from the credential; may be null.</summary>
    [JsonPropertyName("provider")]
    public string? Provider { get; init; }

    /// <summary><c>ios</c>, <c>android</c> or <c>web</c>; may be null.</summary>
    [JsonPropertyName("platform")]
    public string? Platform { get; init; }

    /// <summary>The installation id you registered; null for web devices.</summary>
    [JsonPropertyName("installation_id")]
    public string? InstallationId { get; init; }

    /// <summary><c>active</c>, <c>invalid</c> or <c>revoked</c>; may be null.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>The permission you last sent; may be null.</summary>
    [JsonPropertyName("permission")]
    public string? Permission { get; init; }

    /// <summary>True when the device can receive pushes right now.</summary>
    [JsonPropertyName("eligible")]
    public bool Eligible { get; init; }

    /// <summary>App version you sent; may be null.</summary>
    [JsonPropertyName("app_version")]
    public string? AppVersion { get; init; }

    /// <summary>OS version you sent; may be null.</summary>
    [JsonPropertyName("os_version")]
    public string? OsVersion { get; init; }

    /// <summary>Locale you sent; may be null.</summary>
    [JsonPropertyName("locale")]
    public string? Locale { get; init; }

    /// <summary>Time zone you sent; may be null.</summary>
    [JsonPropertyName("timezone")]
    public string? Timezone { get; init; }

    /// <summary>Browser name (web devices); may be null.</summary>
    [JsonPropertyName("browser")]
    public string? Browser { get; init; }

    /// <summary>Operating system name (web devices); may be null.</summary>
    [JsonPropertyName("os")]
    public string? Os { get; init; }

    /// <summary>Website origin (web devices); may be null.</summary>
    [JsonPropertyName("origin")]
    public string? Origin { get; init; }

    /// <summary>Last time the app was used; may be null.</summary>
    [JsonPropertyName("last_seen_at")]
    public DateTimeOffset? LastSeenAt { get; init; }

    /// <summary>When the device was created; may be null.</summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset? CreatedAt { get; init; }

    /// <summary>When the device was last updated; may be null.</summary>
    [JsonPropertyName("updated_at")]
    public DateTimeOffset? UpdatedAt { get; init; }
}

/// <summary>Raw answer of <c>POST /v1/push/send</c>: <c>{ "send": { … } }</c>.</summary>
public record PushSendResponse
{
    /// <summary>The send result; may be null.</summary>
    [JsonPropertyName("send")]
    public PushSendResult? Send { get; init; }
}

/// <summary>Result of a push send.</summary>
public record PushSendResult
{
    /// <summary><c>queued</c>, <c>duplicate</c> or <c>skipped</c> (see <see cref="PushSendStatuses"/>); may be null.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }

    /// <summary>The key Bento used to deduplicate this send; may be null.</summary>
    [JsonPropertyName("source_key")]
    public string? SourceKey { get; init; }

    /// <summary>One id per device the push was queued for; empty when skipped, null for duplicates.</summary>
    [JsonPropertyName("delivery_ids")]
    [JsonConverter(typeof(FlexibleStringListConverter))]
    public IEnumerable<string>? DeliveryIds { get; init; }

    /// <summary>Why nothing was sent, such as <c>no_eligible_devices</c>; null unless skipped.</summary>
    [JsonPropertyName("skipped_reason")]
    public string? SkippedReason { get; init; }
}

/// <summary>Raw answer of <c>POST /v1/push/opens</c>: <c>{ "open": { … } }</c>.</summary>
public record PushOpenResponse
{
    /// <summary>The open result; may be null.</summary>
    [JsonPropertyName("open")]
    public PushOpenResult? Open { get; init; }
}

/// <summary>Result of reporting a notification open.</summary>
public record PushOpenResult
{
    /// <summary>True the first time this notification is opened; later taps give false and add no event.</summary>
    [JsonPropertyName("first_open")]
    public bool FirstOpen { get; init; }
}

/// <summary>Answer of <c>GET /v1/push/web/config</c>: the public keys a browser needs for <c>PushManager.subscribe()</c>.</summary>
public record PushWebConfig
{
    /// <summary>One entry per web push credential, the one for the requesting origin first; may be null.</summary>
    [JsonPropertyName("web")]
    public IReadOnlyList<PushWebCredential>? Web { get; init; }
}

/// <summary>A web push credential.</summary>
public record PushWebCredential
{
    /// <summary>Send it as <c>credential_id</c> when subscribing; may be null.</summary>
    [JsonPropertyName("credential_id")]
    public long? CredentialId { get; init; }

    /// <summary>The website origin the credential was made for, or <c>web</c> for any origin; may be null.</summary>
    [JsonPropertyName("bundle_id")]
    public string? BundleId { get; init; }

    /// <summary>VAPID public key to pass as <c>applicationServerKey</c>; may be null.</summary>
    [JsonPropertyName("public_key")]
    public string? PublicKey { get; init; }

    /// <summary>Credential status, such as <c>valid</c>; may be null.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; init; }
}
