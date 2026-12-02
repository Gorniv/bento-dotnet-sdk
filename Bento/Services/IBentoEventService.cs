using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Events (<c>POST batch/events</c>): track what subscribers do, update their fields, trigger automations.
/// See <see href="https://bentonow.com/docs/events_api" />. Exports of events are in <see cref="IBentoExportService"/>.
/// </summary>
public interface IBentoEventService
{
    /// <summary>Tracks one event.</summary>
    Task<BentoResponse<T>> TrackEventAsync<T>(EventRequest eventData, CancellationToken cancellationToken = default);

    /// <summary>Tracks one event; throws <see cref="BentoException"/> on failure.</summary>
    Task<EventResponse> TrackEventAsync(EventRequest eventData, CancellationToken cancellationToken = default);

    /// <summary>Tracks 1–1000 events in one request.</summary>
    Task<BentoResponse<T>> TrackEventsAsync<T>(IEnumerable<EventRequest> events, CancellationToken cancellationToken = default);

    /// <summary>Tracks 1–1000 events; throws <see cref="BentoException"/> on failure.</summary>
    Task<EventResponse> TrackEventsAsync(IEnumerable<EventRequest> events, CancellationToken cancellationToken = default);
}
