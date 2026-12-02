using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoSequenceService : IBentoSequenceService
{
    private const string Sequences = "fetch/sequences";

    private readonly IBentoClient _client;

    /// <summary>Creates the service over a Bento client.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public BentoSequenceService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> GetSequencesAsync<T>(int? page = null, CancellationToken cancellationToken = default)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page), page, "Page numbers start at 1.");
        return _client.GetAsync<T>(Sequences, new { page }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BentoResource<SequenceAttributes>>> GetSequencesAsync(int? page = null,
        CancellationToken cancellationToken = default)
    {
        var response = await GetSequencesAsync<BentoList<BentoResource<SequenceAttributes>>>(page, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Get sequences").Data ?? new List<BentoResource<SequenceAttributes>>();
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> CreateSequenceEmailAsync<T>(string sequenceId, SequenceEmailRequest email,
        CancellationToken cancellationToken = default)
    {
        if (sequenceId == null) throw new ArgumentNullException(nameof(sequenceId));
        if (string.IsNullOrWhiteSpace(sequenceId)) throw new ArgumentException("Sequence id is required.", nameof(sequenceId));
        if (email == null) throw new ArgumentNullException(nameof(email));
        email.Validate();

        return _client.PostAsync<T>($"{Sequences}/{Uri.EscapeDataString(sequenceId)}/emails/templates", new { email_template = email },
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoResource<SequenceEmailTemplateAttributes>> CreateSequenceEmailAsync(string sequenceId, SequenceEmailRequest email,
        CancellationToken cancellationToken = default)
    {
        var response = await CreateSequenceEmailAsync<BentoData<BentoResource<SequenceEmailTemplateAttributes>>>(sequenceId, email,
            cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Create sequence email").Data
               ?? throw new BentoException("Create sequence email: Bento returned no data", response.StatusCode);
    }
}
