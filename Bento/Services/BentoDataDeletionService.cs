using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoDataDeletionService : IBentoDataDeletionService
{
    private readonly IBentoClient _client;

    public BentoDataDeletionService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RequestDeletionAsync<T>(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required", nameof(email));

        // site_uuid goes in the query and the body (the client adds both).
        return _client.PostAsync<T>("data_deletion_requests", new { data_deletion_request = new { email } }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DataDeletionOutcome> RequestDeletionAsync(string email, CancellationToken cancellationToken = default)
    {
        var response = await RequestDeletionAsync<DataDeletionResponse>(email, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return DataDeletionOutcome.NotFound;
        }

        response.ThrowIfFailed("Data deletion request");
        return DataDeletionOutcome.Queued;
    }
}
