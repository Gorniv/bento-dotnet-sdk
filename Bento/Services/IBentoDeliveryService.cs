using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Delivery API (<see href="https://bentonow.com/docs/delivery_api" />): transactional delivery health of the site and the
/// delivery events of one recipient. Use it to check what happened to emails queued through <see cref="IBentoEmailService"/>,
/// whose answer counts emails accepted, not delivered.
/// <para>
/// Needs Transactional Platform access for the site (otherwise 403) and is limited to 5 requests per minute
/// (<c>/api/v1/delivery/*</c>; 429 answers are retried as <see cref="BentoOptions.MaxRetries"/> says). Call it from server-side code only.
/// </para>
/// <para>
/// Dates are sent as UTC ISO 8601 timestamps (<c>2026-07-01T00:00:00Z</c>), so the window is exact; for whole days pass
/// midnight boundaries. The start must not be after the end.
/// </para>
/// Typed methods throw <see cref="BentoException"/> when Bento answers with an error or the body carries an <c>error</c>.
/// </summary>
public interface IBentoDeliveryService
{
    /// <summary>Gets the site's delivery report (<c>GET /v1/delivery/report</c>). Without dates Bento reports the last 24 hours.</summary>
    /// <typeparam name="T">Type to read the whole response body as (e.g. <c>JsonElement</c>).</typeparam>
    /// <param name="startDate">Start of the window (<c>start_date</c>); null for Bento's default.</param>
    /// <param name="endDate">End of the window (<c>end_date</c>); null for Bento's default.</param>
    /// <param name="cancellationToken">Cancels the request and any wait before a retry.</param>
    /// <exception cref="ArgumentException"><paramref name="startDate"/> is after <paramref name="endDate"/>.</exception>
    Task<BentoResponse<T>> GetReportAsync<T>(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets the site's delivery report (<c>GET /v1/delivery/report</c>). Without dates Bento reports the last 24 hours.</summary>
    /// <param name="startDate">Start of the window (<c>start_date</c>); null for Bento's default.</param>
    /// <param name="endDate">End of the window (<c>end_date</c>); null for Bento's default.</param>
    /// <param name="cancellationToken">Cancels the request and any wait before a retry.</param>
    /// <returns>The report; its <c>data</c> and <c>meta</c> are raw JSON because the docs do not describe them.</returns>
    /// <exception cref="ArgumentException"><paramref name="startDate"/> is after <paramref name="endDate"/>.</exception>
    /// <exception cref="BentoException">
    /// Bento answered with an error (400 invalid dates, 401 bad credentials, 403 no Transactional Platform access,
    /// 429 rate limit, 503 data unavailable) or the body has an <c>error</c>.
    /// </exception>
    Task<DeliveryReportResponse> GetReportAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the delivery events of one recipient (<c>GET /v1/delivery/events</c>). Without dates Bento searches up to the last 30 days.
    /// </summary>
    /// <typeparam name="T">Type to read the whole response body as.</typeparam>
    /// <param name="email">Recipient email address.</param>
    /// <param name="startDate">Start of the window (<c>start_date</c>); null for Bento's default.</param>
    /// <param name="endDate">End of the window (<c>end_date</c>); null for Bento's default.</param>
    /// <param name="limit">Number of events, 1 to 100; null for Bento's default of 100.</param>
    /// <param name="cancellationToken">Cancels the request and any wait before a retry.</param>
    /// <exception cref="ArgumentNullException"><paramref name="email"/> is null.</exception>
    /// <exception cref="ArgumentException">Empty <paramref name="email"/>, start after end, or <paramref name="limit"/> outside 1 to 100.</exception>
    Task<BentoResponse<T>> GetEventsAsync<T>(string email, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        int? limit = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the delivery events of one recipient (<c>GET /v1/delivery/events</c>). Without dates Bento searches up to the last 30 days.
    /// </summary>
    /// <param name="email">Recipient email address.</param>
    /// <param name="startDate">Start of the window (<c>start_date</c>); null for Bento's default.</param>
    /// <param name="endDate">End of the window (<c>end_date</c>); null for Bento's default.</param>
    /// <param name="limit">Number of events, 1 to 100; null for Bento's default of 100.</param>
    /// <param name="cancellationToken">Cancels the request and any wait before a retry.</param>
    /// <returns>The events (raw JSON each, because the docs do not describe them) and <c>meta</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="email"/> is null.</exception>
    /// <exception cref="ArgumentException">Empty <paramref name="email"/>, start after end, or <paramref name="limit"/> outside 1 to 100.</exception>
    /// <exception cref="BentoException">
    /// Bento answered with an error (400 missing email or invalid dates or limit, 401, 403 no Transactional Platform access,
    /// 429 rate limit, 503 data unavailable) or the body has an <c>error</c>.
    /// </exception>
    Task<DeliveryEventsResponse> GetEventsAsync(string email, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        int? limit = null, CancellationToken cancellationToken = default);
}
