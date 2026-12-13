using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace DC_bot.Interface.Service.Persistence.BotControl;

public interface IBotCommandClient
{

    /// <summary>
    /// Reads the durable command and its outcome by command identifier, returning null when it does not exist.
    /// </summary>
    /// <param name = "commandId">The command id value used by this storage contract.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching value, or null when no value satisfies the documented lookup.</returns>
    Task<BotControlCommandRecord?> GetByCommandIdAsync(string commandId, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a pending mobile command and publishes its worker and realtime notifications within the same transaction.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "userId">The user id value used by this storage contract.</param>
    /// <param name = "type">The type value used by this storage contract.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task yielding the persisted or mapped result described above.</returns>
    Task<BotControlCommandRecord> EnqueueAsync(ulong guildId, ulong userId, string type, CancellationToken cancellationToken);

    /// <summary>
    /// Persists a pending mobile command and publishes its worker and realtime notifications within the same transaction.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "userId">The user id value used by this storage contract.</param>
    /// <param name = "type">The type value used by this storage contract.</param>
    /// <param name = "payloadJson">The payload json value used by this storage contract.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task yielding the persisted or mapped result described above.</returns>
    Task<BotControlCommandRecord> EnqueueAsync(
        ulong guildId,
        ulong userId,
        string type,
        string? payloadJson,
        CancellationToken cancellationToken);
}
