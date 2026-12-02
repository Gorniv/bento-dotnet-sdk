using System;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoValidationService : IBentoValidationService
{
    private readonly IBentoClient _client;

    public BentoValidationService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ValidateEmailAsync<T>(EmailValidationRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.EmailAddress)) throw new ArgumentException("Email is required", nameof(request));

        return _client.PostAsync<T>("experimental/validation", new
        {
            email = request.EmailAddress,
            name = request.FullName,
            user_agent = request.UserAgent,
            ip = request.IpAddress
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ValidateEmailResponse> ValidateEmailAsync(EmailValidationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await ValidateEmailAsync<ValidateEmailResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Email validation");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ValidateEmailWithJesseRulesetAsync<T>(JesseRulesetRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.EmailAddress)) throw new ArgumentException("Email is required", nameof(request));

        return _client.PostAsync<T>("experimental/jesses_ruleset", new
        {
            email = request.EmailAddress,
            block_free_providers = request.BlockFreeProviders,
            wiggleroom = request.Wiggleroom
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<JesseRulesetResponse> ValidateEmailWithJesseRulesetAsync(JesseRulesetRequest request, CancellationToken cancellationToken = default)
    {
        var response = await ValidateEmailWithJesseRulesetAsync<JesseRulesetResponse>(request, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Jesse's ruleset validation");
    }
}
