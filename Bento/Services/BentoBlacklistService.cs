using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoBlacklistService : IBentoBlacklistService
{
    private readonly IBentoClient _client;

    public BentoBlacklistService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetBlacklistStatusAsync<T>(BlacklistStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Domain) == string.IsNullOrWhiteSpace(request.IpAddress))
            throw new ArgumentException("Provide either a domain or an IPv4 address", nameof(request));

        // Raw values: BentoClient URL-encodes them. The old path "experimental/blacklist.json" is legacy.
        var query = new
        {
            domain = string.IsNullOrWhiteSpace(request.Domain) ? null : request.Domain,
            ip = string.IsNullOrWhiteSpace(request.IpAddress) ? null : request.IpAddress
        };
        return _client.GetAsync<T>("experimental/blacklist", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BlacklistResponse> GetBlacklistStatusAsync(BlacklistStatusRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GetBlacklistStatusAsync<JsonElement>(request, cancellationToken).ConfigureAwait(false);
        var root = response.GetDataOrThrow("Blacklist check");

        // Bento answers an object; the docs' example wraps it in "data": [ … ], so accept both.
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
        {
            root = data.GetArrayLength() > 0 ? data[0] : default;
        }

        return root.ValueKind == JsonValueKind.Object
            ? root.Deserialize<BlacklistResponse>(BentoJson.Options) ?? new BlacklistResponse()
            : throw new BentoException("Blacklist check: Bento returned no result", response.StatusCode);
    }
}
