using System.Threading;
using System.Threading.Tasks;

namespace Bento;

/// <summary>
/// Low-level HTTP client for the Bento API (<see href="https://bentonow.com/docs/api/reference" />).
/// Every request gets HTTP Basic auth, a <c>User-Agent</c> and the <c>site_uuid</c> query parameter; JSON object bodies of
/// POST, PATCH and DELETE also get <c>site_uuid</c> (some endpoints read it only from the body). 429 answers, and 503 on GET,
/// are retried as <see cref="BentoOptions.MaxRetries"/> says.
/// </summary>
public interface IBentoClient
{
    /// <summary>GET request.</summary>
    /// <param name="endpoint">Path under <c>/api/v1/</c>, e.g. <c>fetch/subscribers</c>; it may carry its own query string, escaped by the caller.</param>
    /// <param name="queryParams">
    /// Query parameters: an object (<c>new { email }</c>; <c>[JsonPropertyName]</c> names are used) or a dictionary for names
    /// such as <c>created_at[gt]</c>. Pass the values raw: the client URL-encodes them, so a value escaped beforehand is escaped
    /// twice (<c>a@b.com</c> becomes <c>a%2540b.com</c> and matches nothing). Nulls are skipped, lists become comma-separated,
    /// numbers, booleans and dates are written culture-invariant (ISO 8601 for dates).
    /// </param>
    /// <param name="cancellationToken">Cancels the request and any wait before a retry.</param>
    Task<BentoResponse<T>> GetAsync<T>(string endpoint, object? queryParams = null, CancellationToken cancellationToken = default);

    /// <summary>POST request with a JSON body.</summary>
    Task<BentoResponse<T>> PostAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default);

    /// <summary>PATCH request with a JSON body.</summary>
    Task<BentoResponse<T>> PatchAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default);

    /// <summary>DELETE request, with an optional JSON body (Bento's tag deletion reads the tag name from the body).</summary>
    Task<BentoResponse<T>> DeleteAsync<T>(string endpoint, object? data = null, CancellationToken cancellationToken = default);
}
