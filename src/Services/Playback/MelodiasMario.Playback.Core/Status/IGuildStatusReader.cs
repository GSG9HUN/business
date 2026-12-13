using DC_bot.Interface.Service.Persistence.Models.GuildBotStatus;

namespace DC_bot.Interface.Service.Persistence.GuildBotStatus;

public interface IGuildStatusReader
{
    /// <summary>
    /// Reads persisted voice status for the requested guild identifiers without tracking the returned entities.
    /// </summary>
    /// <param name = "guildIds">The guild identifiers whose persisted states are requested.</param>
    /// <param name = "ct">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task yielding the persisted or mapped result described above.</returns>
    Task<IReadOnlyDictionary<ulong, GuildBotStatusRecord>> GetByGuildIdsAsync(
        IReadOnlyCollection<ulong> guildIds,
        CancellationToken ct = default);
}
