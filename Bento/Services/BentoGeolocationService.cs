using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
#pragma warning disable CS0618 // The interface is obsolete on purpose; the implementation stays for old callers.
public class BentoGeolocationService : IBentoGeolocationService
{
    private readonly IBentoClient _client;

    public BentoGeolocationService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GeolocateIpAsync<T>(GeolocationRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.IpAddress)) throw new ArgumentException("IP address is required", nameof(request));
        return _client.GetAsync<T>("experimental/geolocation", new { ip = request.IpAddress }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<GeolocationResponse> GeolocateIpAsync(GeolocationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GeolocateIpAsync<GeolocationResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("IP geolocation");
    }
}
#pragma warning restore CS0618
