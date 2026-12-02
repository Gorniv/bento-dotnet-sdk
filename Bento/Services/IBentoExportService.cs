using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Cursor-based exports of subscribers and events (<c>GET fetch/exports</c>, <c>GET fetch/exports/events</c>).
/// See <see href="https://bentonow.com/docs/subscribers#export-subscribers" /> and
/// <see href="https://bentonow.com/docs/events_api#export-events" />.
/// </summary>
/// <remarks>
/// A team admin has to turn on "Allow Export and Search API" in Settings > Security (on for Enterprise); otherwise Bento answers 422.
/// At most 2 export requests may run at once per site (429 <c>export_busy</c>); 503 <c>export_unavailable</c> means retry the same
/// cursor. The client retries 429, and 503 on GET, by itself (<see cref="BentoOptions.MaxRetries"/>).
/// </remarks>
public interface IBentoExportService
{
    /// <summary>One page of subscribers.</summary>
    Task<BentoResponse<T>> ExportSubscribersAsync<T>(SubscriberExportRequest request, CancellationToken cancellationToken = default);

    /// <summary>One page of subscribers; throws <see cref="BentoException"/> on failure.</summary>
    Task<ExportPage<SubscriberResponse>> ExportSubscribersAsync(SubscriberExportRequest request, CancellationToken cancellationToken = default);

    /// <summary>Every subscriber matching the filters, page by page until the cursor runs out.</summary>
    IAsyncEnumerable<SubscriberResponse> ExportAllSubscribersAsync(SubscriberExportRequest request, CancellationToken cancellationToken = default);

    /// <summary>One page of events of one type.</summary>
    Task<BentoResponse<T>> ExportEventsAsync<T>(EventExportRequest request, CancellationToken cancellationToken = default);

    /// <summary>One page of events; throws <see cref="BentoException"/> on failure.</summary>
    Task<ExportPage<BentoResource<ExportedEventAttributes>>> ExportEventsAsync(EventExportRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every event of one type in the window, page by page. Stops at the 10,000-event cap of one export
    /// (<see cref="ExportMeta.Truncated"/>): continue with a new export from the last <c>created_at</c>.
    /// </summary>
    IAsyncEnumerable<BentoResource<ExportedEventAttributes>> ExportAllEventsAsync(EventExportRequest request, CancellationToken cancellationToken = default);
}
