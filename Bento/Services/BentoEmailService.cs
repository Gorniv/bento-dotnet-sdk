using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoEmailService : IBentoEmailService
{
    private readonly IBentoClient _client;

    public BentoEmailService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SendEmailAsync<T>(EmailRequest email, CancellationToken cancellationToken = default)
    {
        if (email == null) throw new ArgumentNullException(nameof(email));
        return SendBatchEmailsAsync<T>(new[] { email }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<EmailResponse> SendEmailAsync(EmailRequest email, CancellationToken cancellationToken = default)
    {
        if (email == null) throw new ArgumentNullException(nameof(email));
        return SendBatchEmailsAsync(new[] { email }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SendBatchEmailsAsync<T>(IEnumerable<EmailRequest> emails, CancellationToken cancellationToken = default)
    {
        var list = BentoRequestHelpers.Batch(emails, BentoRequestHelpers.MaxEmailsPerBatch, nameof(emails), "email");
        if (list.Any(e => string.IsNullOrWhiteSpace(e.To) || string.IsNullOrWhiteSpace(e.From) || string.IsNullOrWhiteSpace(e.Subject) ||
                          string.IsNullOrWhiteSpace(e.HtmlBody)))
            throw new ArgumentException("Every email needs to, from, subject and html_body", nameof(emails));

        return _client.PostAsync<T>("batch/emails", new CreateEmailsRequest(list), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EmailResponse> SendBatchEmailsAsync(IEnumerable<EmailRequest> emails, CancellationToken cancellationToken = default)
    {
        var response = await SendBatchEmailsAsync<EmailResponse>(emails, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Send emails");
    }
}
