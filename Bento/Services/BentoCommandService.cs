using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Extensions;
using Bento.Models;

namespace Bento.Services;

/// <inheritdoc />
public class BentoCommandService : IBentoCommandService
{
    private readonly IBentoClient _client;

    public BentoCommandService(IBentoClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ExecuteCommandAsync<T>(CommandRequest command, CancellationToken cancellationToken = default)
    {
        if (command == null) throw new ArgumentNullException(nameof(command));
        return ExecuteBatchCommandsAsync<T>(new[] { command }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<BentoBatchResult> ExecuteCommandAsync(CommandRequest command, CancellationToken cancellationToken = default)
    {
        var response = await ExecuteCommandAsync<BentoBatchResult>(command, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Execute command");
    }

    /// <inheritdoc />
    public Task<BentoResponse<T>> ExecuteBatchCommandsAsync<T>(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default) =>
        _client.PostAsync<T>("fetch/commands", new BatchCommandRequest { Command = Validate(commands) }, cancellationToken);

    /// <inheritdoc />
    public async Task<BentoBatchResult> ExecuteBatchCommandsAsync(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default)
    {
        var response = await ExecuteBatchCommandsAsync<BentoBatchResult>(commands, cancellationToken).ConfigureAwait(false);
        return response.GetDataOrThrow("Execute batch commands");
    }

    /// <summary>1–100 commands, each with a command name and an email.</summary>
    internal static List<CommandRequest> Validate(IEnumerable<CommandRequest> commands)
    {
        var list = BentoRequestHelpers.Batch(commands, BentoRequestHelpers.MaxCommandsPerRequest, nameof(commands), "command");
        foreach (var command in list)
        {
            if (string.IsNullOrWhiteSpace(command.Command))
                throw new ArgumentException("All commands must have valid Command property", nameof(commands));
            if (string.IsNullOrWhiteSpace(command.Email))
                throw new ArgumentException("All commands must have valid Email property", nameof(commands));
        }

        return list;
    }
}
