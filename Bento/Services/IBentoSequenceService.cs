using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Sequences, Bento's timed email series (<see href="https://bentonow.com/docs/sequences_api" />): list them with their
/// emails and stats, and add an email to a sequence. Changing an existing sequence email's subject or HTML goes through
/// the Email Templates API (<c>PATCH /v1/fetch/emails/templates/:id</c>).
/// </summary>
public interface IBentoSequenceService
{
    /// <summary>Get Sequences: one page of sequences, as the raw response.</summary>
    /// <param name="page">Page number, from 1; null for the first page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="page"/> is below 1.</exception>
    Task<BentoResponse<T>> GetSequencesAsync<T>(int? page = null, CancellationToken cancellationToken = default);

    /// <summary>Get Sequences: one page of sequences with their emails and stats. An empty list means no more pages.</summary>
    /// <param name="page">Page number, from 1; null for the first page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="page"/> is below 1.</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<IReadOnlyList<BentoResource<SequenceAttributes>>> GetSequencesAsync(int? page = null, CancellationToken cancellationToken = default);

    /// <summary>Create Sequence Email: adds an email to a sequence, as the raw response.</summary>
    /// <param name="sequenceId">Sequence id from Get Sequences.</param>
    /// <param name="email">The email to add.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="email"/> is null.</exception>
    /// <exception cref="System.ArgumentException">A blank id or an invalid <paramref name="email"/> (see <see cref="SequenceEmailRequest.Validate"/>).</exception>
    Task<BentoResponse<T>> CreateSequenceEmailAsync<T>(string sequenceId, SequenceEmailRequest email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Create Sequence Email: adds an email to a sequence and returns the created template (HTTP 201). An unknown sequence
    /// gives 404; a missing subject or HTML, or invalid delay fields, give 422.
    /// </summary>
    /// <param name="sequenceId">Sequence id from Get Sequences.</param>
    /// <param name="email">The email to add.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="email"/> is null.</exception>
    /// <exception cref="System.ArgumentException">A blank id or an invalid <paramref name="email"/> (see <see cref="SequenceEmailRequest.Validate"/>).</exception>
    /// <exception cref="BentoException">The call failed.</exception>
    Task<BentoResource<SequenceEmailTemplateAttributes>> CreateSequenceEmailAsync(string sequenceId, SequenceEmailRequest email,
        CancellationToken cancellationToken = default);
}
