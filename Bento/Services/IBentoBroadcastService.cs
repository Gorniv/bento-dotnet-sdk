using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Broadcasts (one-time marketing sends): list, get, create, update, and the authors that may send them.
/// See <see href="https://bentonow.com/docs/broadcasts" />.
/// </summary>
/// <remarks>
/// There is no delete or "send now": a broadcast sends when it is approved and its <c>send_at</c> comes. Without approval a created
/// broadcast stays a draft. <c>inclusive_tags</c>: a subscriber needs all of them; <c>exclusive_tags</c>: any of them excludes.
/// </remarks>
public interface IBentoBroadcastService
{
    /// <summary>
    /// Lists broadcasts, 10 per page. <paramref name="status"/> is one of <see cref="BroadcastStatuses"/>; Bento's default is
    /// <c>sent</c>. <paramref name="siteUuid"/> overrides the configured site.
    /// </summary>
    Task<BentoResponse<T>> GetBroadcastsAsync<T>(int? page = null, string? siteUuid = null, string? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Lists broadcasts; throws <see cref="BentoException"/> on failure.</summary>
    Task<BroadcastListResponse> GetBroadcastsAsync(int? page = null, string? siteUuid = null, string? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Gets one broadcast with content, author, audience and schedule (drafts included).</summary>
    /// <param name="id">Numeric id or a <c>broadcast_…</c> id.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<BentoResponse<T>> GetBroadcastAsync<T>(string id, CancellationToken cancellationToken = default);

    /// <summary>Gets one broadcast; null when it is not on the site (HTTP 404).</summary>
    Task<BentoResource<BroadcastDetailAttributes>?> GetBroadcastAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Creates one broadcast (a draft unless approved).</summary>
    Task<BentoResponse<T>> CreateBroadcastAsync<T>(BroadcastRequest broadcast, CancellationToken cancellationToken = default);

    /// <summary>Creates one broadcast; check <see cref="BatchBroadcastResponse.Failures"/> for a rejected item.</summary>
    Task<BatchBroadcastResponse> CreateBroadcastAsync(BroadcastRequest broadcast, CancellationToken cancellationToken = default);

    /// <summary>Creates 1–15 broadcasts in one request; items are accepted or rejected one by one.</summary>
    Task<BentoResponse<T>> CreateBatchBroadcastsAsync<T>(IEnumerable<BroadcastRequest> broadcasts, CancellationToken cancellationToken = default);

    /// <summary>Creates 1–15 broadcasts; check <see cref="BatchBroadcastResponse.Failures"/> for rejected items.</summary>
    Task<BatchBroadcastResponse> CreateBatchBroadcastsAsync(IEnumerable<BroadcastRequest> broadcasts, CancellationToken cancellationToken = default);

    /// <summary>Changes a broadcast that has not started sending; only the set properties are sent, all saved together.</summary>
    Task<BentoResponse<T>> UpdateBroadcastAsync<T>(string id, BroadcastUpdate update, CancellationToken cancellationToken = default);

    /// <summary>Changes a broadcast and returns it; throws <see cref="BentoException"/> (409 when it already started sending).</summary>
    Task<BentoResource<BroadcastDetailAttributes>> UpdateBroadcastAsync(string id, BroadcastUpdate update, CancellationToken cancellationToken = default);

    /// <summary>Lists the authors of the site (<c>GET fetch/authors</c>).</summary>
    Task<BentoResponse<T>> GetAuthorsAsync<T>(int? page = null, CancellationToken cancellationToken = default);

    /// <summary>Lists the authors of the site; throws <see cref="BentoException"/> on failure.</summary>
    Task<List<BentoResource<AuthorAttributes>>> GetAuthorsAsync(int? page = null, CancellationToken cancellationToken = default);
}
