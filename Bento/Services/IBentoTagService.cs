using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Tag definitions: list, create, discard (<c>fetch/tags</c>). To tag a subscriber use commands, events or the import.
/// See <see href="https://bentonow.com/docs/tags_api" />.
/// </summary>
public interface IBentoTagService
{
    /// <summary>Lists the tags of the site.</summary>
    Task<BentoResponse<T>> GetTagsAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>Lists the tags of the site; throws <see cref="BentoException"/> on failure.</summary>
    Task<List<TagResponse>> GetTagsAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates one tag.</summary>
    Task<BentoResponse<T>> CreateTagAsync<T>(TagRequest request, CancellationToken cancellationToken = default);

    /// <summary>Creates one tag and returns it.</summary>
    Task<TagResponse> CreateTagAsync(TagRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards a tag (<c>DELETE fetch/tags/:id</c> with the name in the body). Bento toggles the state: calling it for a
    /// discarded tag restores it.
    /// </summary>
    /// <param name="id">Tag id from <see cref="GetTagsAsync(CancellationToken)"/>.</param>
    /// <param name="name">Tag name; Bento finds the tag by it.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<BentoResponse<T>> DeleteTagAsync<T>(string id, string name, CancellationToken cancellationToken = default);

    /// <summary>Discards (or restores) a tag and returns Bento's message.</summary>
    Task<TagDeleteResponse> DeleteTagAsync(string id, string name, CancellationToken cancellationToken = default);
}
