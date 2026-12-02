using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoGenderService : IBentoGenderService
{
    private readonly IBentoClient _client;

    public BentoGenderService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> PredictGenderAsync<T>(GenderRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new ArgumentException("Name is required", nameof(request));
        return _client.PostAsync<T>("experimental/gender", new { name = request.FullName }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<GenderResponse> PredictGenderAsync(GenderRequest request, CancellationToken cancellationToken = default)
    {
        var response = await PredictGenderAsync<GenderResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Gender prediction");
    }
}
