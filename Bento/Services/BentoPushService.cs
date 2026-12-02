using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoPushService : IBentoPushService
{
    private const string DevicesPath = "push/devices";

    private readonly IBentoClient _client;

    /// <summary>Creates the service.</summary>
    /// <param name="client">The Bento client for API communication.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    public BentoPushService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RegisterDeviceAsync<T>(PushDeviceRequest device, CancellationToken cancellationToken = default)
    {
        if (device == null) throw new ArgumentNullException(nameof(device));
        device.Validate();
        return _client.PostAsync<T>(DevicesPath, device, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PushDeviceRegistration> RegisterDeviceAsync(PushDeviceRequest device, CancellationToken cancellationToken = default)
    {
        var response = await RegisterDeviceAsync<PushDeviceRegistration>(device, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Register push device");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> RemoveDeviceAsync<T>(long credentialId, string? installationId = null, string? endpoint = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(installationId) && string.IsNullOrWhiteSpace(endpoint))
            throw new ArgumentException("Send the installation id, or the endpoint for a web device.", nameof(installationId));

        var body = new { credential_id = credentialId, installation_id = installationId, endpoint };
        return _client.DeleteAsync<T>(DevicesPath, body, cancellationToken);
    }

    /// <inheritdoc />
    public async Task RemoveDeviceAsync(long credentialId, string? installationId = null, string? endpoint = null,
        CancellationToken cancellationToken = default)
    {
        var response = await RemoveDeviceAsync<object>(credentialId, installationId, endpoint, cancellationToken).ConfigureAwait(false);
        response.ThrowIfFailed("Remove push device");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> SendAsync<T>(PushSendRequest push, CancellationToken cancellationToken = default)
    {
        if (push == null) throw new ArgumentNullException(nameof(push));
        push.Validate();
        return _client.PostAsync<T>("push/send", push, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PushSendResult> SendAsync(PushSendRequest push, CancellationToken cancellationToken = default)
    {
        const string operation = "Send push";
        var response = await SendAsync<PushSendResponse>(push, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow(operation).Send
               ?? throw new BentoException($"{operation}: Bento returned no send result", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ReportOpenAsync<T>(string openToken, DateTimeOffset? openedAt = null, string? actionId = null,
        CancellationToken cancellationToken = default)
    {
        if (openToken == null) throw new ArgumentNullException(nameof(openToken));
        if (string.IsNullOrWhiteSpace(openToken)) throw new ArgumentException("Open token is required.", nameof(openToken));
        if (actionId != null && actionId.Length > 64) throw new ArgumentException("Action id can be up to 64 characters.", nameof(actionId));

        var body = new { open_token = openToken, opened_at = openedAt, action_id = actionId };
        return _client.PostAsync<T>("push/opens", body, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PushOpenResult> ReportOpenAsync(string openToken, DateTimeOffset? openedAt = null, string? actionId = null,
        CancellationToken cancellationToken = default)
    {
        const string operation = "Report push open";
        var response = await ReportOpenAsync<PushOpenResponse>(openToken, openedAt, actionId, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow(operation).Open
               ?? throw new BentoException($"{operation}: Bento returned no open result", response.StatusCode);
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetWebConfigAsync<T>(CancellationToken cancellationToken = default) =>
        _client.GetAsync<T>("push/web/config", null, cancellationToken);

    /// <inheritdoc />
    public async Task<PushWebConfig> GetWebConfigAsync(CancellationToken cancellationToken = default)
    {
        var response = await GetWebConfigAsync<PushWebConfig>(cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get push web config");
    }
}
