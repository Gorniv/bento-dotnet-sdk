using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Saved audience segments (<see href="https://bentonow.com/docs/segments_api" />): list them, read one, check whether an
/// email matches, and change a segment's name, description or rules. Creating segments through the API is not available
/// yet (<c>POST /v1/fetch/segments</c> answers 501) and segments cannot be deleted through the API, so neither is offered.
/// </summary>
public interface IBentoSegmentService
{
    /// <summary>Get Segments: all kept segments, ordered by name, as the raw response.</summary>
    /// <typeparam name="T">Type to read the body into, e.g. <see cref="System.Text.Json.JsonElement"/>.</typeparam>
    Task<BentoResponse<T>> GetSegmentsAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>Get Segments: all kept segments, ordered by name. Deleted or discarded segments are not returned.</summary>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<IReadOnlyList<BentoResource<SegmentAttributes>>> GetSegmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Get Segment: one segment by id, as the raw response.</summary>
    /// <param name="id">Segment id, such as <c>seg_12345</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException"><paramref name="id"/> is null or blank.</exception>
    Task<BentoResponse<T>> GetSegmentAsync<T>(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get Segment: one segment by id, or null when Bento answers 404 (the segment is deleted or belongs to another site).
    /// </summary>
    /// <param name="id">Segment id, such as <c>seg_12345</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException"><paramref name="id"/> is null or blank.</exception>
    /// <exception cref="BentoException">The call failed with another status.</exception>
    Task<BentoResource<SegmentAttributes>?> GetSegmentAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Match Segment: checks whether an email address is in a segment, as the raw response.</summary>
    /// <param name="id">Segment id.</param>
    /// <param name="email">Email address; sent in the JSON body and normalized by Bento.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException"><paramref name="id"/> or <paramref name="email"/> is null or blank.</exception>
    Task<BentoResponse<T>> MatchSegmentAsync<T>(string id, string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Match Segment: checks whether an email address is in a segment. An email that is not a subscriber on this site gives
    /// <c>match: false</c>; a missing or invalid email is answered with 422, and many checks of one segment with 429.
    /// </summary>
    /// <param name="id">Segment id.</param>
    /// <param name="email">Email address; sent in the JSON body and normalized by Bento.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentException"><paramref name="id"/> or <paramref name="email"/> is null or blank.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<SegmentMatch> MatchSegmentAsync(string id, string email, CancellationToken cancellationToken = default);

    /// <summary>Update Segment: changes a segment's name, description or rules, as the raw response.</summary>
    /// <param name="id">Segment id.</param>
    /// <param name="update">What to change; unset properties keep their value.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="update"/> is null.</exception>
    /// <exception cref="System.ArgumentException">A blank id, nothing to change, a blank name or a query that is not a JSON object.</exception>
    Task<BentoResponse<T>> UpdateSegmentAsync<T>(string id, SegmentUpdateRequest update, CancellationToken cancellationToken = default);

    /// <summary>
    /// Update Segment: changes a segment's name, description or rules and returns the saved segment. A new
    /// <c>visitor_event_query</c> replaces the old one. A blank name or invalid rules are answered with 422 (the
    /// <see cref="BentoException"/> message carries Bento's <c>errors</c> list) and leave the segment unchanged; a segment
    /// from another site, or a deleted one, gives 404.
    /// </summary>
    /// <param name="id">Segment id.</param>
    /// <param name="update">What to change; unset properties keep their value.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="update"/> is null.</exception>
    /// <exception cref="System.ArgumentException">A blank id, nothing to change, a blank name or a query that is not a JSON object.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<BentoResource<SegmentAttributes>> UpdateSegmentAsync(string id, SegmentUpdateRequest update, CancellationToken cancellationToken = default);
}
