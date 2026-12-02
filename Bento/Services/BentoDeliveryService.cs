using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoDeliveryService : IBentoDeliveryService
{
    /// <summary>Most events one Recipient Events request returns.</summary>
    public const int MaxEventsLimit = 100;

    private const string ReportEndpoint = "delivery/report";
    private const string EventsEndpoint = "delivery/events";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoDeliveryService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetReportAsync<T>(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        CancellationToken cancellationToken = default)
    {
        ValidateWindow(startDate, endDate);
        return _client.GetAsync<T>(ReportEndpoint, new { start_date = Format(startDate), end_date = Format(endDate) }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DeliveryReportResponse> GetReportAsync(DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        CancellationToken cancellationToken = default)
    {
        const string operation = "Get delivery report";
        var response = await GetReportAsync<DeliveryReportResponse>(startDate, endDate, cancellationToken).ConfigureAwait(false);
        var report = response.GetDataOrThrow(operation);
        ThrowIfBodyError(report.Error, response, operation);
        return report;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetEventsAsync<T>(string email, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        int? limit = null, CancellationToken cancellationToken = default)
    {
        if (email == null) throw new ArgumentNullException(nameof(email));
        if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Recipient email cannot be empty.", nameof(email));
        if (limit is < 1 or > MaxEventsLimit)
            throw new ArgumentOutOfRangeException(nameof(limit), limit, $"Limit must be 1 to {MaxEventsLimit}.");
        ValidateWindow(startDate, endDate);

        return _client.GetAsync<T>(EventsEndpoint,
            new { email, start_date = Format(startDate), end_date = Format(endDate), limit }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DeliveryEventsResponse> GetEventsAsync(string email, DateTimeOffset? startDate = null, DateTimeOffset? endDate = null,
        int? limit = null, CancellationToken cancellationToken = default)
    {
        const string operation = "Get delivery events";
        var response = await GetEventsAsync<DeliveryEventsResponse>(email, startDate, endDate, limit, cancellationToken).ConfigureAwait(false);
        var events = response.GetDataOrThrow(operation);
        ThrowIfBodyError(events.Error, response, operation);
        return events;
    }

    private static void ValidateWindow(DateTimeOffset? startDate, DateTimeOffset? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && startDate.Value > endDate.Value)
            throw new ArgumentException($"Start date {Format(startDate)} is after end date {Format(endDate)}.", nameof(startDate));
    }

    /// <summary>UTC ISO 8601 to the second, as in the docs' examples (<c>2026-07-01T00:00:00Z</c>).</summary>
    private static string? Format(DateTimeOffset? date) =>
        date?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static void ThrowIfBodyError<T>(string? error, BentoResponse<T> response, string operation)
    {
        if (!string.IsNullOrWhiteSpace(error))
            throw new BentoException($"{operation} failed (HTTP {(int)response.StatusCode}): {error}", response.StatusCode);
    }
}
