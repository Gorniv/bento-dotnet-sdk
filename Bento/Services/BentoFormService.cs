using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoFormService : IBentoFormService
{
    private const string ResponsesEndpoint = "fetch/responses";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoFormService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetResponsesAsync<T>(string formIdentifier, CancellationToken cancellationToken = default)
    {
        if (formIdentifier == null) throw new ArgumentNullException(nameof(formIdentifier));
        if (string.IsNullOrWhiteSpace(formIdentifier)) throw new ArgumentException("Form identifier cannot be empty.", nameof(formIdentifier));

        return _client.GetAsync<T>(ResponsesEndpoint, new { id = formIdentifier }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<BentoResource<FormResponseAttributes>>> GetResponsesAsync(string formIdentifier,
        CancellationToken cancellationToken = default)
    {
        var response = await GetResponsesAsync<BentoList<BentoResource<FormResponseAttributes>>>(formIdentifier, cancellationToken)
            .ConfigureAwait(false);
        response.ThrowIfFailed("Get form responses");
        return response.Data?.Data ?? new List<BentoResource<FormResponseAttributes>>();
    }
}
