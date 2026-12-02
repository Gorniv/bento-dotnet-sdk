using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoExportService : IBentoExportService
{
    private readonly IBentoClient _client;

    public BentoExportService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ExportSubscribersAsync<T>(SubscriberExportRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        CheckLimit(request.Limit, nameof(request));

        var query = new Dictionary<string, object?>
        {
            ["limit"] = request.Limit,
            ["cursor"] = string.IsNullOrWhiteSpace(request.Cursor) ? null : request.Cursor,
            ["tags"] = BentoRequestHelpers.Tags(request.Tags),
            ["segment_id"] = request.SegmentId
        };
        BentoRequestHelpers.AddDateFilter(query, "created_at", request.CreatedAt);
        BentoRequestHelpers.AddDateFilter(query, "updated_at", request.UpdatedAt);
        BentoRequestHelpers.AddDateFilter(query, "last_event_at", request.LastEventAt);
        BentoRequestHelpers.AddDateFilter(query, "unsubscribed_at", request.UnsubscribedAt);

        return _client.GetAsync<T>("fetch/exports", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ExportPage<SubscriberResponse>> ExportSubscribersAsync(SubscriberExportRequest request, CancellationToken cancellationToken = default)
    {
        var response = await ExportSubscribersAsync<ExportPage<SubscriberResponse>>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Export subscribers");
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<SubscriberResponse> ExportAllSubscribersAsync(SubscriberExportRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var page = request;
        while (true)
        {
            var result = await ExportSubscribersAsync(page, cancellationToken).ConfigureAwait(false);
            foreach (var subscriber in result.Data ?? new List<SubscriberResponse>())
            {
                yield return subscriber;
            }

            var next = result.Meta?.NextCursor;
            if (string.IsNullOrEmpty(next)) yield break;
            page = page with { Cursor = next };
        }
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ExportEventsAsync<T>(EventExportRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Type)) throw new ArgumentException("Event type is required", nameof(request));
        CheckLimit(request.Limit, nameof(request));

        var query = new Dictionary<string, object?>
        {
            ["type"] = request.Type,
            ["limit"] = request.Limit,
            ["cursor"] = string.IsNullOrWhiteSpace(request.Cursor) ? null : request.Cursor
        };
        if (request.CreatedAt != null)
        {
            query["created_at[gt]"] = request.CreatedAt.Gt;
            query["created_at[gte]"] = request.CreatedAt.Gte;
            query["created_at[lt]"] = request.CreatedAt.Lt;
            query["created_at[lte]"] = request.CreatedAt.Lte;
        }

        return _client.GetAsync<T>("fetch/exports/events", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ExportPage<BentoResource<ExportedEventAttributes>>> ExportEventsAsync(EventExportRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await ExportEventsAsync<ExportPage<BentoResource<ExportedEventAttributes>>>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Export events");
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<BentoResource<ExportedEventAttributes>> ExportAllEventsAsync(EventExportRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var page = request;
        while (true)
        {
            var result = await ExportEventsAsync(page, cancellationToken).ConfigureAwait(false);
            foreach (var item in result.Data ?? new List<BentoResource<ExportedEventAttributes>>())
            {
                yield return item;
            }

            var next = result.Meta?.NextCursor;
            if (string.IsNullOrEmpty(next) || result.Meta?.Truncated == true) yield break;
            page = page with { Cursor = next };
        }
    }

    private static void CheckLimit(int? limit, string paramName)
    {
        if (limit is < 1 or > 1000) throw new ArgumentOutOfRangeException(paramName, limit, "Limit must be from 1 to 1000");
    }
}
