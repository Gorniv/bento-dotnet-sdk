using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoFieldService : IBentoFieldService
{
    private readonly IBentoClient _client;

    public BentoFieldService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetFieldsAsync<T>(CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>("fetch/fields", null, cancellationToken);

    /// <inheritdoc />
    public async Task<FieldsResponse> GetFieldsAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetFieldsAsync<FieldsResponse>(cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get fields");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateFieldAsync<T>(FieldRequest field, CancellationToken cancellationToken = default)
    {
        if (field == null) throw new ArgumentNullException(nameof(field));
        field.Validate();
        return _client.PostAsync<T>("fetch/fields", new CreateFieldRequest(field), cancellationToken);
    }

    /// <inheritdoc />
    public async Task<FieldResponse> CreateFieldAsync(FieldRequest field, CancellationToken cancellationToken = default)
    {
        var response = await CreateFieldAsync<BentoData<FieldResponse>>(field, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Create field").Data
               ?? throw new BentoException("Create field: Bento returned no field", response.StatusCode);
    }
}
