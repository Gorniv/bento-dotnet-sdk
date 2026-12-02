using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Sends emails through Bento (<c>POST batch/emails</c>, 1–60 emails per request, no attachments).
/// See <see href="https://bentonow.com/docs/emails_api" />.
/// </summary>
/// <remarks>
/// The answer counts emails accepted into the queue, not delivered ones: suppression (unsubscribed when not transactional, hard
/// bounce, complaint) may still drop a recipient. <c>from</c> must be an author of the account (403 otherwise). Non-transactional
/// emails need <c>{{ visitor.unsubscribe_url }}</c> in the HTML.
/// </remarks>
public interface IBentoEmailService
{
    /// <summary>Queues one email.</summary>
    Task<BentoResponse<T>> SendEmailAsync<T>(EmailRequest email, CancellationToken cancellationToken = default);

    /// <summary>Queues one email; throws <see cref="BentoException"/> on failure.</summary>
    Task<EmailResponse> SendEmailAsync(EmailRequest email, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–60 emails in one request.</summary>
    Task<BentoResponse<T>> SendBatchEmailsAsync<T>(IEnumerable<EmailRequest> emails, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–60 emails; throws <see cref="BentoException"/> on failure.</summary>
    Task<EmailResponse> SendBatchEmailsAsync(IEnumerable<EmailRequest> emails, CancellationToken cancellationToken = default);
}
