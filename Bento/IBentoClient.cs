using System.Threading.Tasks;

namespace Bento;

public interface IBentoClient
{
    /// <summary>GET request; <c>site_uuid</c> is always added.</summary>
    /// <param name="endpoint">Path under <c>/api/v1/</c>; it may carry its own query string, escaped by the caller.</param>
    /// <param name="queryParams">
    /// Query parameters as an object (<c>new { email }</c>). Pass the values raw: the client URL-encodes them, so a
    /// value escaped beforehand is escaped twice (<c>a@b.com</c> becomes <c>a%2540b.com</c> and matches nothing).
    /// </param>
    Task<BentoResponse<T>> GetAsync<T>(string endpoint, object? queryParams = null);
    Task<BentoResponse<T>> PostAsync<T>(string endpoint, object? data = null);
}