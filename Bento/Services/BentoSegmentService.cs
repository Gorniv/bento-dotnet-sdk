using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoSegmentService : IBentoSegmentService
{
    private const string Segments = "fetch/segments";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoSegmentService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSegmentsAsync<T>(CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(Segments, cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<BentoResource<SegmentAttributes>>> GetSegmentsAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetSegmentsAsync<BentoList<BentoResource<SegmentAttributes>>>(cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get segments").Data ?? new List<BentoResource<SegmentAttributes>>();
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSegmentAsync<T>(string id, CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>(SegmentPath(id), cancellationToken: cancellationToken);

    /// <inheritdoc />
    public async Task<BentoResource<SegmentAttributes>?> GetSegmentAsync(string id, CancellationToken cancellationToken = default)
    {
        var response = await GetSegmentAsync<BentoData<BentoResource<SegmentAttributes>>>(id, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        return response.GetDataOrThrow("Get segment").Data;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> MatchSegmentAsync<T>(string id, string email, CancellationToken cancellationToken = default)
    {
        var path = SegmentPath(id) + "/match";
        if (email == null) throw new ArgumentNullException(nameof(email));
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.", nameof(email));

        return _client.PostAsync<T>(path, new { email }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SegmentMatch> MatchSegmentAsync(string id, string email, CancellationToken cancellationToken = default)
    {
        var response = await MatchSegmentAsync<BentoData<SegmentMatch>>(id, email, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Match segment").Data
               ?? throw new BentoException("Match segment: Bento returned no data", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> UpdateSegmentAsync<T>(string id, SegmentUpdateRequest update, CancellationToken cancellationToken = default)
    {
        var path = SegmentPath(id);
        if (update == null) throw new ArgumentNullException(nameof(update));
        update.Validate();

        return _client.PatchAsync<T>(path, new { segment = update }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<SegmentAttributes>> UpdateSegmentAsync(string id, SegmentUpdateRequest update,
        CancellationToken cancellationToken = default)
    {
        var response = await UpdateSegmentAsync<BentoData<BentoResource<SegmentAttributes>>>(id, update, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Update segment").Data
               ?? throw new BentoException("Update segment: Bento returned no data", response.StatusCode);
    }

    private static string SegmentPath(string id)
    {
        if (id == null) throw new ArgumentNullException(nameof(id));
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Segment id is required.", nameof(id));
        return $"{Segments}/{Uri.EscapeDataString(id)}";
    }
}
