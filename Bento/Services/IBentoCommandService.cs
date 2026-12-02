using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bento.Models;

namespace Bento.Services;

/// <summary>
/// Subscriber commands (<c>POST fetch/commands</c>): add or remove a tag or field, subscribe, unsubscribe, change email.
/// See <see href="https://bentonow.com/docs/subscribers#run-command" />.
/// </summary>
/// <remarks>
/// Bento queues commands and applies them with a delay; the answer only says how many were accepted (<c>{ "results": n }</c>).
/// Up to 100 commands per request. Build them with <see cref="CommandRequestHelper"/>.
/// </remarks>
public interface IBentoCommandService
{
    /// <summary>Queues one command.</summary>
    Task<BentoResponse<T>> ExecuteCommandAsync<T>(CommandRequest command, CancellationToken cancellationToken = default);

    /// <summary>Queues one command and returns how many were accepted.</summary>
    Task<BentoBatchResult> ExecuteCommandAsync(CommandRequest command, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–100 commands in one request.</summary>
    Task<BentoResponse<T>> ExecuteBatchCommandsAsync<T>(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default);

    /// <summary>Queues 1–100 commands and returns how many were accepted.</summary>
    Task<BentoBatchResult> ExecuteBatchCommandsAsync(IEnumerable<CommandRequest> commands, CancellationToken cancellationToken = default);
}
