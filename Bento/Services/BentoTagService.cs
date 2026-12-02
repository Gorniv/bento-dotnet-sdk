using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoTagService : IBentoTagService
{
    private readonly IBentoClient _client;

    public BentoTagService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetTagsAsync<T>(CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>("fetch/tags", null, cancellationToken);

    /// <inheritdoc />
    public async Task<List<TagResponse>> GetTagsAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetTagsAsync<BentoList<TagResponse>>(cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get tags").Data ?? new List<TagResponse>();
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateTagAsync<T>(TagRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        return _client.PostAsync<T>("fetch/tags", new CreateTagRequest(request), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TagResponse> CreateTagAsync(TagRequest request, CancellationToken cancellationToken = default)
    {
        var response = await CreateTagAsync<BentoData<TagResponse>>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Create tag").Data
               ?? throw new BentoException("Create tag: Bento returned no tag", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> DeleteTagAsync<T>(string id, string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Tag id is required", nameof(id));
        Validate(new TagRequest(name));
        return _client.DeleteAsync<T>($"fetch/tags/{Uri.EscapeDataString(id)}", new CreateTagRequest(new TagRequest(name)), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TagDeleteResponse> DeleteTagAsync(string id, string name, CancellationToken cancellationToken = default)
    {
        var response = await DeleteTagAsync<TagDeleteResponse>(id, name, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Delete tag");
    }

    private static void Validate(TagRequest request)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Tag name is required", nameof(request));
    }
}
