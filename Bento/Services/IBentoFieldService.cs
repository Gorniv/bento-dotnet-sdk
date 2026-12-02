using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Custom field definitions: list and create (<c>fetch/fields</c>). To set a value on a subscriber use commands, events or
/// the import. See <see href="https://bentonow.com/docs/fields" />.
/// </summary>
public interface IBentoFieldService
{
    /// <summary>Lists the custom fields of the site.</summary>
    Task<BentoResponse<T>> GetFieldsAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>Lists the custom fields; throws <see cref="BentoException"/> on failure.</summary>
    Task<FieldsResponse> GetFieldsAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates one field. Spaces in the key become underscores; the display name is generated from the key.</summary>
    Task<BentoResponse<T>> CreateFieldAsync<T>(FieldRequest field, CancellationToken cancellationToken = default);

    /// <summary>Creates one field and returns it.</summary>
    Task<FieldResponse> CreateFieldAsync(FieldRequest field, CancellationToken cancellationToken = default);
}
