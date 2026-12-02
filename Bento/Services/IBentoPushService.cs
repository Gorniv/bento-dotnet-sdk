using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Push notifications (<see href="https://bentonow.com/docs/push_api" />): register and remove subscriber devices, send a push
/// to one subscriber, report opens and read the web push config. Push needs Bento Chat on the plan and an approved account;
/// otherwise every endpoint answers 403. Call the device and send endpoints from your own server only. Browser
/// subscriptions (<c>/push/web/subscriptions</c>) are left out: Bento accepts them only from your website's origin.
/// Each call has a generic method that returns the raw <see cref="BentoResponse{T}"/> and a typed one that returns the model
/// and throws <see cref="BentoException"/> on failure.
/// </summary>
public interface IBentoPushService
{
    /// <summary>
    /// Registers a device, or updates it when it is already known (<c>POST /v1/push/devices</c>). Call it when the app starts,
    /// gets a new token or sees a permission change. A new email or uuid adds the subscriber.
    /// </summary>
    /// <param name="device">Subscriber selector, credential, device details; web devices send a subscription instead of installation id and token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException">The device is null.</exception>
    /// <exception cref="ArgumentException">A required field is missing or a value breaks a documented rule.</exception>
    Task<BentoResponse<T>> RegisterDeviceAsync<T>(PushDeviceRequest device, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="RegisterDeviceAsync{T}"/>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<PushDeviceRegistration> RegisterDeviceAsync(PushDeviceRequest device, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops sending to a device (<c>DELETE /v1/push/devices</c>), for example when someone logs out. Removing a device that is
    /// already gone also succeeds (204). The attributes go in the JSON body.
    /// </summary>
    /// <param name="credentialId">The credential the device was registered with.</param>
    /// <param name="installationId">The installation id you registered (app devices).</param>
    /// <param name="endpoint">The subscription endpoint (web devices), used when there is no installation id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">Neither an installation id nor an endpoint is given.</exception>
    Task<BentoResponse<T>> RemoveDeviceAsync<T>(long credentialId, string? installationId = null, string? endpoint = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="RemoveDeviceAsync{T}"/>
    /// <exception cref="BentoException">The call failed (404 when no device matches).</exception>
    Task RemoveDeviceAsync(long credentialId, string? installationId = null, string? endpoint = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a push to one subscriber who is already in Bento (<c>POST /v1/push/send</c>), by default to their most recently
    /// used device. Bento answers 202 when deliveries were queued and 200 for duplicates and skips.
    /// </summary>
    /// <param name="push">Subscriber selector, title, body and options.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException">The push is null.</exception>
    /// <exception cref="ArgumentException">A required field is missing or a value breaks a documented rule.</exception>
    Task<BentoResponse<T>> SendAsync<T>(PushSendRequest push, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends a push to one subscriber who is already in Bento (<c>POST /v1/push/send</c>) and returns the <c>send</c> object:
    /// <c>queued</c>, <c>duplicate</c> or <c>skipped</c>.
    /// </summary>
    /// <param name="push">Subscriber selector, title, body and options.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException">The push is null.</exception>
    /// <exception cref="ArgumentException">A required field is missing or a value breaks a documented rule.</exception>
    /// <exception cref="BentoException">The call failed (for example 404 for an unknown subscriber, 422 with details).</exception>
    Task<PushSendResult> SendAsync(PushSendRequest push, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records that a notification was tapped (<c>POST /v1/push/opens</c>) and adds a <c>$push_opened</c> event; only the first
    /// open counts.
    /// </summary>
    /// <param name="openToken">The <c>bento_open_token</c> value from the notification data.</param>
    /// <param name="openedAt">Time of the tap; Bento uses now when it is missing or out of range.</param>
    /// <param name="actionId">Id of the tapped button, up to 64 characters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">The token is empty or the action id is too long.</exception>
    Task<BentoResponse<T>> ReportOpenAsync<T>(string openToken, DateTimeOffset? openedAt = null, string? actionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records that a notification was tapped (<c>POST /v1/push/opens</c>) and returns the <c>open</c> object, whose
    /// <see cref="PushOpenResult.FirstOpen"/> is true only for the first open.
    /// </summary>
    /// <param name="openToken">The <c>bento_open_token</c> value from the notification data.</param>
    /// <param name="openedAt">Time of the tap; Bento uses now when it is missing or out of range.</param>
    /// <param name="actionId">Id of the tapped button, up to 64 characters.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">The token is empty or the action id is too long.</exception>
    /// <exception cref="BentoException">The call failed (404 for an unknown token).</exception>
    Task<PushOpenResult> ReportOpenAsync(string openToken, DateTimeOffset? openedAt = null, string? actionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the web push credentials and their VAPID public keys (<c>GET /v1/push/web/config</c>).</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<BentoResponse<T>> GetWebConfigAsync<T>(CancellationToken cancellationToken = default);

    /// <inheritdoc cref="GetWebConfigAsync{T}"/>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<PushWebConfig> GetWebConfigAsync(CancellationToken cancellationToken = default);
}
