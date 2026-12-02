using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Subscribers: find, create, import, search, activity, and commands.
/// See <see href="https://bentonow.com/docs/subscribers" />.
/// </summary>
/// <remarks>
/// Import (<c>batch/subscribers</c>) goes through background queues and does not trigger flows; changes may take a few minutes
/// to show. Commands are queued too and are applied with a delay. Search and Export need "Allow Export and Search API".
/// For large exports see <see cref="IBentoExportService"/>.
/// </remarks>
public interface IBentoSubscriberService
{
    /// <summary>Finds a subscriber by email, or by UUID when <paramref name="uuid"/> is set (the email may then be empty).</summary>
    Task<BentoResponse<T>> FindSubscriberAsync<T>(string email, string? uuid = null, CancellationToken cancellationToken = default);

    /// <summary>Finds a subscriber by email or UUID; null when Bento does not know it.</summary>
    Task<SubscriberResponse?> FindSubscriberAsync(string email, string? uuid = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="FindSubscriberAsync{T}(string, string?, CancellationToken)"/>
    Task<BentoResponse<T>> FindSubscriberAsync<T>(FindSubscriberRequest request, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="FindSubscriberAsync(string, string?, CancellationToken)"/>
    Task<SubscriberResponse?> FindSubscriberAsync(FindSubscriberRequest request, CancellationToken cancellationToken = default);

    /// <summary>Creates a subscriber (<c>POST fetch/subscribers</c>); this may trigger automations.</summary>
    Task<BentoResponse<T>> CreateSubscriberAsync<T>(SubscriberRequest subscriber, CancellationToken cancellationToken = default);

    /// <summary>Creates a subscriber and returns it.</summary>
    Task<SubscriberResponse> CreateSubscriberAsync(SubscriberRequest subscriber, CancellationToken cancellationToken = default);

    /// <summary>Imports or updates 1–1000 subscribers (<c>batch/subscribers</c>). Does not trigger flows.</summary>
    Task<BentoResponse<T>> ImportSubscribersAsync<T>(IEnumerable<SubscriberRequest> subscribers, CancellationToken cancellationToken = default);

    /// <summary>Imports subscribers and returns how many rows were queued and rejected.</summary>
    Task<ImportSubscribersResponse> ImportSubscribersAsync(IEnumerable<SubscriberRequest> subscribers, CancellationToken cancellationToken = default);

    /// <summary>Searches subscribers (<c>GET fetch/search</c>, up to 100 per page) by tags, segment and date ranges.</summary>
    Task<BentoResponse<T>> SearchSubscribersAsync<T>(SearchSubscribersRequest request, CancellationToken cancellationToken = default);

    /// <summary>Searches subscribers and returns one page.</summary>
    Task<SearchSubscribersResponse> SearchSubscribersAsync(SearchSubscribersRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Engagement summary and latest events of one subscriber (<c>GET fetch/subscribers/activity</c>), by email or UUID.
    /// <paramref name="limit"/> is 1–100 recent events (Bento's default is 25).
    /// </summary>
    Task<BentoResponse<T>> GetSubscriberActivityAsync<T>(string? email, string? uuid = null, int? limit = null, CancellationToken cancellationToken = default);

    /// <summary>Subscriber activity; null when the address is not a subscriber of the site (HTTP 404).</summary>
    Task<BentoResource<SubscriberActivityAttributes>?> GetSubscriberActivityAsync(string? email, string? uuid = null, int? limit = null,
        CancellationToken cancellationToken = default);

    /// <summary>Queues one command (<c>fetch/commands</c>). Same as <see cref="IBentoCommandService.ExecuteCommandAsync{T}"/>.</summary>
    Task<BentoResponse<T>> RunCommandAsync<T>(CommandRequest command, CancellationToken cancellationToken = default);

    /// <summary>Queues one command and returns how many were accepted.</summary>
    Task<BentoBatchResult> RunCommandAsync(CommandRequest command, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–100 commands in one request.</summary>
    Task<BentoResponse<T>> RunCommandsAsync<T>(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–100 commands and returns how many were accepted.</summary>
    Task<BentoBatchResult> RunCommandsAsync(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default);
}
