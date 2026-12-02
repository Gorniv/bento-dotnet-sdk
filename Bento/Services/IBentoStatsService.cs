using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Statistics: site, segment, report and ads attribution (<c>stats/*</c>). Server-side only; limited to 30 requests per hour.
/// See <see href="https://bentonow.com/docs/stats" />.
/// </summary>
public interface IBentoStatsService
{
    /// <summary>User, subscriber and unsubscriber counts of the site.</summary>
    Task<BentoResponse<T>> GetSiteStatsAsync<T>(SiteStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Site counts; throws <see cref="BentoException"/> on failure.</summary>
    Task<StatsResponse> GetSiteStatsAsync(SiteStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Counts of one segment (zeros when the segment does not exist).</summary>
    Task<BentoResponse<T>> GetSegmentStatsAsync<T>(SegmentStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Segment counts; throws <see cref="BentoException"/> on failure.</summary>
    Task<StatsResponse> GetSegmentStatsAsync(SegmentStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Data of one report.</summary>
    Task<BentoResponse<T>> GetReportStatsAsync<T>(ReportStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Report data; throws <see cref="BentoException"/> on failure.</summary>
    Task<ReportStatsResponse> GetReportStatsAsync(ReportStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Signups, customers and revenue by attribution dimension (<c>stats/ads</c>).</summary>
    Task<BentoResponse<T>> GetAdsStatsAsync<T>(AdsStatsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Ads attribution stats; throws <see cref="BentoException"/> on failure.</summary>
    Task<AdsStatsResponse> GetAdsStatsAsync(AdsStatsRequest request, CancellationToken cancellationToken = default);
}
