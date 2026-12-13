using DC_bot.Db;
using DC_bot.Entities.Discovery;
using DC_bot.Interface.Service.Persistence.Discovery;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Repositories.Discovery;

/// <summary>Persists discovery settings without changing unrelated guild or mobile preferences.</summary>
/// <param name="factory">Creates independent database contexts.</param>
public sealed class DiscoverySettingsRepository(IDbContextFactory<BotDbContext> factory) : IDiscoverySettingsRepository
{

    /// <inheritdoc />
    public async Task<bool> GetAutoplayAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.GuildMusicSettings.Where(item => item.GuildId == guildId)
            .Select(item => item.AutoplayEnabled)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task SetAutoplayAsync(ulong guildId, bool enabled, CancellationToken cancellationToken = default)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var item = await db.GuildMusicSettings.SingleOrDefaultAsync(item => item.GuildId == guildId, token);

            if (item is null)
            {
                item = new GuildMusicSettingsEntity { GuildId = guildId };
                db.GuildMusicSettings.Add(item);
            }

            item.AutoplayEnabled = enabled;
            await db.SaveChangesAsync(token);
        }, cancellationToken);
    }
}
