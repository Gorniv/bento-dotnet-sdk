using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoStatsService : IBentoStatsService
{
    private readonly IBentoClient _client;

    public BentoStatsService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSiteStatsAsync<T>(SiteStatsRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        // Raw values: BentoClient URL-encodes them and adds the configured site_uuid when this one is empty.
        return _client.GetAsync<T>("stats/site", new { site_uuid = Site(request.SiteUuid) }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StatsResponse> GetSiteStatsAsync(SiteStatsRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GetSiteStatsAsync<StatsResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get site stats");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSegmentStatsAsync<T>(SegmentStatsRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.SegmentId)) throw new ArgumentException("SegmentId is required", nameof(request));
        return _client.GetAsync<T>("stats/segment", new { site_uuid = Site(request.SiteUuid), segment_id = request.SegmentId }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StatsResponse> GetSegmentStatsAsync(SegmentStatsRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GetSegmentStatsAsync<StatsResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get segment stats");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetReportStatsAsync<T>(ReportStatsRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.ReportId)) throw new ArgumentException("ReportId is required", nameof(request));
        return _client.GetAsync<T>("stats/report", new { site_uuid = Site(request.SiteUuid), report_id = request.ReportId }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ReportStatsResponse> GetReportStatsAsync(ReportStatsRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GetReportStatsAsync<ReportStatsResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get report stats");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetAdsStatsAsync<T>(AdsStatsRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        var query = new
        {
            dimension = Empty(request.Dimension),
            value = Empty(request.Value),
            start_date = Empty(request.StartDate),
            end_date = Empty(request.EndDate),
            revenue_mode = Empty(request.RevenueMode)
        };
        return _client.GetAsync<T>("stats/ads", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<AdsStatsResponse> GetAdsStatsAsync(AdsStatsRequest request, CancellationToken cancellationToken = default)
    {
        var response = await GetAdsStatsAsync<AdsStatsResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get ads stats");
    }

    private static string? Site(string? siteUuid) => Empty(siteUuid);

    private static string? Empty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
