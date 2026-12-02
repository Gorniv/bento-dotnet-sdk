using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoModerationService : IBentoModerationService
{
    private readonly IBentoClient _client;

    public BentoModerationService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ModerateContentAsync<T>(ContentModerationRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Content)) throw new ArgumentException("Content is required", nameof(request));
        return _client.PostAsync<T>("experimental/content_moderation", new { content = request.Content }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ContentModerationResponse> ModerateContentAsync(ContentModerationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await ModerateContentAsync<ContentModerationResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Content moderation");
    }
}
