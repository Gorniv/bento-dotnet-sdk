using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// GDPR data deletion (<c>POST data_deletion_requests</c>; note: not under <c>fetch/</c>).
/// See <see href="https://bentonow.com/docs/data_deletion_requests_api" />.
/// </summary>
/// <remarks>
/// Bento anonymizes the subscriber asynchronously: 202 means accepted, not done. The email must exist on the site (404 otherwise).
/// Integrations can create the person again later, without the old unsubscribe state. The rate limit is low (the docs say 10 per
/// hour in one place and 1,000 per day in another); 429 answers carry <see cref="BentoResponse{T}.RetryAfter"/>.
/// </remarks>
public interface IBentoDataDeletionService
{
    /// <summary>Asks Bento to anonymize the subscriber with this email.</summary>
    Task<BentoResponse<T>> RequestDeletionAsync<T>(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks Bento to anonymize the subscriber; returns <see cref="DataDeletionOutcome.Queued"/> or
    /// <see cref="DataDeletionOutcome.NotFound"/> and throws <see cref="BentoException"/> on any other answer.
    /// </summary>
    Task<DataDeletionOutcome> RequestDeletionAsync(string email, CancellationToken cancellationToken = default);
}
