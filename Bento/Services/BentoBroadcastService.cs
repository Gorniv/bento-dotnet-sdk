using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoBroadcastService : IBentoBroadcastService
{
    private readonly IBentoClient _client;

    public BentoBroadcastService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetBroadcastsAsync<T>(int? page = null, string? siteUuid = null, string? status = null,
        CancellationToken cancellationToken = default)
    {
        if (page is < 1) throw new ArgumentOutOfRangeException(nameof(page), page, "Page must be greater than 0");

        var query = new
        {
            page,
            status = string.IsNullOrWhiteSpace(status) ? null : status,
            site_uuid = string.IsNullOrWhiteSpace(siteUuid) ? null : siteUuid
        };
        return _client.GetAsync<T>("fetch/broadcasts", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BroadcastListResponse> GetBroadcastsAsync(int? page = null, string? siteUuid = null, string? status = null,
        CancellationToken cancellationToken = default)
    {
        var response = await GetBroadcastsAsync<BroadcastListResponse>(page, siteUuid, status, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get broadcasts");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetBroadcastAsync<T>(string id, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Broadcast id is required", nameof(id));
        return _client.GetAsync<T>($"fetch/broadcasts/{Uri.EscapeDataString(id)}", null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<BroadcastDetailAttributes>?> GetBroadcastAsync(string id, CancellationToken cancellationToken = default)
    {
        var response = await GetBroadcastAsync<BentoData<BentoResource<BroadcastDetailAttributes>>>(id, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        return response.GetDataOrThrow("Get broadcast").Data;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateBroadcastAsync<T>(BroadcastRequest broadcast, CancellationToken cancellationToken = default)
    {
        if (broadcast == null) throw new ArgumentNullException(nameof(broadcast));
        return CreateBatchBroadcastsAsync<T>(new[] { broadcast }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<BatchBroadcastResponse> CreateBroadcastAsync(BroadcastRequest broadcast, CancellationToken cancellationToken = default)
    {
        if (broadcast == null) throw new ArgumentNullException(nameof(broadcast));
        return CreateBatchBroadcastsAsync(new[] { broadcast }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateBatchBroadcastsAsync<T>(IEnumerable<BroadcastRequest> broadcasts, CancellationToken cancellationToken = default)
    {
        var list = BentoRequestHelpers.Batch(broadcasts, BentoRequestHelpers.MaxBroadcastsPerBatch, nameof(broadcasts), "broadcast");
        foreach (var broadcast in list)
        {
            if (string.IsNullOrWhiteSpace(broadcast.Name) || string.IsNullOrWhiteSpace(broadcast.Subject) ||
                string.IsNullOrWhiteSpace(broadcast.Content) || string.IsNullOrWhiteSpace(broadcast.Type))
                throw new ArgumentException("Every broadcast needs a name, subject, content and type", nameof(broadcasts));
            if ((broadcast.From == null) == (broadcast.AuthorId == null))
                throw new ArgumentException("Set either From or AuthorId on every broadcast, not both", nameof(broadcasts));
            if (broadcast.Approved == true && broadcast.SendAt == null)
                throw new ArgumentException("An approved broadcast needs SendAt", nameof(broadcasts));
        }

        return _client.PostAsync<T>("batch/broadcasts", new CreateBroadcastsRequest(list), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BatchBroadcastResponse> CreateBatchBroadcastsAsync(IEnumerable<BroadcastRequest> broadcasts, CancellationToken cancellationToken = default)
    {
        var response = await CreateBatchBroadcastsAsync<BatchBroadcastResponse>(broadcasts, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Create broadcasts");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> UpdateBroadcastAsync<T>(string id, BroadcastUpdate update, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Broadcast id is required", nameof(id));
        if (update == null) throw new ArgumentNullException(nameof(update));
        if (update.BatchSizePerHour is < 10 or > 500_000)
            throw new ArgumentOutOfRangeException(nameof(update), update.BatchSizePerHour, "BatchSizePerHour must be from 10 to 500,000");
        if (update.RemoveSegment && !string.IsNullOrWhiteSpace(update.SegmentId))
            throw new ArgumentException("Set either SegmentId or RemoveSegment, not both", nameof(update));

        // A dictionary keeps an explicit null (segment_id: null unlinks the segment); unset properties are left out.
        var broadcast = new Dictionary<string, object?>();
        void Set(string key, object? value)
        {
            if (value != null) broadcast[key] = value;
        }

        Set("name", update.Name);
        Set("subject", update.Subject);
        Set("content", update.Content);
        Set("type", update.Type);
        Set("preview_text", update.PreviewText);
        Set("author_id", update.AuthorId);
        Set("segment_id", update.SegmentId);
        if (update.RemoveSegment) broadcast["segment_id"] = null;
        Set("inclusive_tags", update.InclusiveTags?.ToList());
        Set("exclusive_tags", update.ExclusiveTags?.ToList());
        Set("send_at", update.SendAt);
        Set("batch_size_per_hour", update.BatchSizePerHour);
        Set("approved", update.Approved);
        if (broadcast.Count == 0) throw new ArgumentException("Nothing to update", nameof(update));

        return _client.PatchAsync<T>($"fetch/broadcasts/{Uri.EscapeDataString(id)}", new { broadcast }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<BroadcastDetailAttributes>> UpdateBroadcastAsync(string id, BroadcastUpdate update,
        CancellationToken cancellationToken = default)
    {
        var response = await UpdateBroadcastAsync<BentoData<BentoResource<BroadcastDetailAttributes>>>(id, update, cancellationToken)
            .ConfigureAwait(false);
        return response.GetDataOrThrow("Update broadcast").Data
               ?? throw new BentoException("Update broadcast: Bento returned no broadcast", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetAuthorsAsync<T>(int? page = null, CancellationToken cancellationToken = default)
    {
        if (page is < 1) throw new ArgumentOutOfRangeException(nameof(page), page, "Page must be greater than 0");
        return _client.GetAsync<T>("fetch/authors", new { page }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<BentoResource<AuthorAttributes>>> GetAuthorsAsync(int? page = null, CancellationToken cancellationToken = default)
    {
        var response = await GetAuthorsAsync<BentoList<BentoResource<AuthorAttributes>>>(page, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get authors").Data ?? new List<BentoResource<AuthorAttributes>>();
    }
}
