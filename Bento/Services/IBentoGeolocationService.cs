using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Service for IP geolocation via Bento API.
/// Uses experimental/geolocation endpoint (<see href="https://bentonow.com/docs/utility" />).
/// Legacy: Bento turned GeoIP lookup off, so the endpoint always answers <c>{}</c> and every field of the response is empty.
/// Kept only so old callers compile.
/// </summary>
public interface IBentoGeolocationService
{
    /// <summary>
    /// Geolocate IP address (generic response)
    /// </summary>
    /// <typeparam name="T">Response type</typeparam>
    /// <param name="request">Geolocation request with IPv4 address</param>
    /// <returns>Generic geolocation response</returns>
    [System.Obsolete("Bento turned GeoIP lookup off: experimental/geolocation always answers {}. Do not build on it.")]
    Task<BentoResponse<T>> GeolocateIpAsync<T>(GeolocationRequest request, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Geolocate IP address
    /// Attempts to geolocate the provided IPv4 address with detailed location data
    /// </summary>
    /// <param name="request">Geolocation request with IPv4 address</param>
    /// <returns>Geolocation data with country, city, coordinates etc. (some fields may be null)</returns>
    [System.Obsolete("Bento turned GeoIP lookup off: experimental/geolocation always answers {}. Do not build on it.")]
    Task<GeolocationResponse> GeolocateIpAsync(GeolocationRequest request, CancellationToken cancellationToken = default);
}