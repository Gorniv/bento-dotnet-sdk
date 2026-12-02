using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoEventService : IBentoEventService
{
    private readonly IBentoClient _client;

    public BentoEventService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> TrackEventAsync<T>(EventRequest eventData, CancellationToken cancellationToken = default)
    {
        if (eventData == null) throw new ArgumentNullException(nameof(eventData));
        return TrackEventsAsync<T>(new[] { eventData }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EventResponse> TrackEventAsync(EventRequest eventData, CancellationToken cancellationToken = default)
    {
        if (eventData == null) throw new ArgumentNullException(nameof(eventData));
        return await TrackEventsAsync(new[] { eventData }, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> TrackEventsAsync<T>(IEnumerable<EventRequest> events, CancellationToken cancellationToken = default)
    {
        var list = BentoRequestHelpers.Batch(events, BentoRequestHelpers.MaxEventsPerBatch, nameof(events), "event");
        if (list.Any(e => string.IsNullOrWhiteSpace(e.Type) || string.IsNullOrWhiteSpace(e.Email)))
            throw new ArgumentException("Every event needs a type and an email", nameof(events));

        return _client.PostAsync<T>("batch/events", new CreateEventsRequest(list), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EventResponse> TrackEventsAsync(IEnumerable<EventRequest> events, CancellationToken cancellationToken = default)
    {
        var response = await TrackEventsAsync<EventResponse>(events, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Track events");
    }
}
