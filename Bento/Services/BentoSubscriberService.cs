using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoSubscriberService : IBentoSubscriberService
{
    private readonly IBentoClient _client;

    public BentoSubscriberService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> FindSubscriberAsync<T>(string email, string? uuid = null, CancellationToken cancellationToken = default)
    {
        var hasUuid = !string.IsNullOrWhiteSpace(uuid);
        if (string.IsNullOrWhiteSpace(email) && !hasUuid)
            throw new ArgumentNullException(nameof(email), "Either an email or a UUID is required");

        // Raw values: BentoClient URL-encodes query parameters itself.
        var query = new { email = string.IsNullOrWhiteSpace(email) ? null : email, uuid = hasUuid ? uuid : null };
        return _client.GetAsync<T>("fetch/subscribers", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SubscriberResponse?> FindSubscriberAsync(string email, string? uuid = null, CancellationToken cancellationToken = default)
    {
        var response = await FindSubscriberAsync<BentoData<SubscriberResponse>>(email, uuid, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.ThrowIfFailed("Find subscriber");
        return response.Data?.Data;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> FindSubscriberAsync<T>(FindSubscriberRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.Uuid))
            throw new ArgumentException("Either Email or Uuid must be provided", nameof(request));

        return FindSubscriberAsync<T>(request.Email ?? string.Empty, request.Uuid, cancellationToken);
    }

    /// <inheritdoc />
    public Task<SubscriberResponse?> FindSubscriberAsync(FindSubscriberRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Email) && string.IsNullOrWhiteSpace(request.Uuid))
            throw new ArgumentException("Either Email or Uuid must be provided", nameof(request));

        return FindSubscriberAsync(request.Email ?? string.Empty, request.Uuid, cancellationToken);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateSubscriberAsync<T>(SubscriberRequest subscriber, CancellationToken cancellationToken = default)
    {
        if (subscriber == null) throw new ArgumentNullException(nameof(subscriber));
        if (string.IsNullOrWhiteSpace(subscriber.Email)) throw new ArgumentException("Email is required", nameof(subscriber));

        // Custom fields sit next to the documented keys: don't replace this with plain serialization of the record.
        return _client.PostAsync<T>("fetch/subscribers", new { subscriber = BentoRequestHelpers.SubscriberItem(subscriber) }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SubscriberResponse> CreateSubscriberAsync(SubscriberRequest subscriber, CancellationToken cancellationToken = default)
    {
        var response = await CreateSubscriberAsync<BentoData<SubscriberResponse>>(subscriber, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Create subscriber").Data
               ?? throw new BentoException("Create subscriber: Bento returned no subscriber", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ImportSubscribersAsync<T>(IEnumerable<SubscriberRequest> subscribers, CancellationToken cancellationToken = default)
    {
        var list = BentoRequestHelpers.Batch(subscribers, BentoRequestHelpers.MaxSubscribersPerImport, nameof(subscribers), "subscriber");
        if (list.Any(s => string.IsNullOrWhiteSpace(s.Email)))
            throw new ArgumentException("All subscribers must have valid email addresses", nameof(subscribers));

        var request = new { subscribers = list.Select(BentoRequestHelpers.SubscriberItem).ToList() };
        return _client.PostAsync<T>("batch/subscribers", request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ImportSubscribersResponse> ImportSubscribersAsync(IEnumerable<SubscriberRequest> subscribers, CancellationToken cancellationToken = default)
    {
        var response = await ImportSubscribersAsync<ImportSubscribersResponse>(subscribers, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Import subscribers");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SearchSubscribersAsync<T>(SearchSubscribersRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Page < 1) throw new ArgumentException("Page must be greater than 0", nameof(request));

        var query = new Dictionary<string, object?>
        {
            ["page"] = request.Page,
            ["tags"] = BentoRequestHelpers.Tags(request.Tags),
            ["segment_id"] = request.SegmentId
        };
        BentoRequestHelpers.AddDateFilter(query, "created_at", request.CreatedAt);
        BentoRequestHelpers.AddDateFilter(query, "updated_at", request.UpdatedAt);
        BentoRequestHelpers.AddDateFilter(query, "last_event_at", request.LastEventAt);
        BentoRequestHelpers.AddDateFilter(query, "unsubscribed_at", request.UnsubscribedAt);

        return _client.GetAsync<T>("fetch/search", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SearchSubscribersResponse> SearchSubscribersAsync(SearchSubscribersRequest request, CancellationToken cancellationToken = default)
    {
        var response = await SearchSubscribersAsync<SearchSubscribersResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Search subscribers");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSubscriberActivityAsync<T>(string? email, string? uuid = null, int? limit = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(uuid))
            throw new ArgumentException("Either an email or a UUID is required", nameof(email));
        if (limit is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limit), limit, "Limit must be from 1 to 100");

        var query = new
        {
            email = string.IsNullOrWhiteSpace(email) ? null : email,
            uuid = string.IsNullOrWhiteSpace(uuid) ? null : uuid,
            limit
        };
        return _client.GetAsync<T>("fetch/subscribers/activity", query, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<SubscriberActivityAttributes>?> GetSubscriberActivityAsync(string? email, string? uuid = null, int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var response = await GetSubscriberActivityAsync<BentoData<BentoResource<SubscriberActivityAttributes>>>(email, uuid, limit, cancellationToken)
            .ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.ThrowIfFailed("Get subscriber activity");
        return response.Data?.Data;
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RunCommandAsync<T>(CommandRequest command, CancellationToken cancellationToken = default)
    {
        if (command == null) throw new ArgumentNullException(nameof(command));
        return RunCommandsAsync<T>(new[] { command }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoBatchResult> RunCommandAsync(CommandRequest command, CancellationToken cancellationToken = default)
    {
        var response = await RunCommandAsync<BentoBatchResult>(command, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Run command");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RunCommandsAsync<T>(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default) =>
        _client.PostAsync<T>("fetch/commands", new BatchCommandRequest { Command = BentoCommandService.Validate(commands) }, cancellationToken);

    /// <inheritdoc />
    public async Task<BentoBatchResult> RunCommandsAsync(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default)
    {
        var response = await RunCommandsAsync<BentoBatchResult>(commands, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Run commands");
    }
}
