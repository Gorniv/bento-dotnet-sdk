using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Form responses: the submissions of a Bento form (<see href="https://bentonow.com/docs/concepts/forms" />).
/// <para>
/// <c>GET /v1/fetch/responses?id=…</c> is what the official Node, PHP and Laravel SDKs call, but it is not in Bento's API
/// reference, so its shape is not guaranteed: the typed models follow the Node SDK types; use the generic method to read anything else.
/// </para>
/// Typed methods throw <see cref="BentoException"/> when Bento answers with an error.
/// </summary>
public interface IBentoFormService
{
    /// <summary>Gets all responses of a form (<c>GET /v1/fetch/responses?id=…</c>; not in the API reference).</summary>
    /// <typeparam name="T">Type to read the whole response body as (e.g. <c>JsonElement</c>).</typeparam>
    /// <param name="formIdentifier">The form's identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="System.ArgumentNullException"><paramref name="formIdentifier"/> is null.</exception>
    /// <exception cref="System.ArgumentException"><paramref name="formIdentifier"/> is empty.</exception>
    Task<BentoResponse<T>> GetResponsesAsync<T>(string formIdentifier, CancellationToken cancellationToken = default);

    /// <summary>Gets all responses of a form (<c>GET /v1/fetch/responses?id=…</c>; not in the API reference).</summary>
    /// <param name="formIdentifier">The form's identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The responses (<c>data</c>); empty when Bento returns none.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="formIdentifier"/> is null.</exception>
    /// <exception cref="System.ArgumentException"><paramref name="formIdentifier"/> is empty.</exception>
    /// <exception cref="BentoException">Bento answered with an error.</exception>
    Task<List<BentoResource<FormResponseAttributes>>> GetResponsesAsync(string formIdentifier, CancellationToken cancellationToken = default);
}
