using DC_bot.Entities.Discovery;
using DC_bot.Entities.MusicControl;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.MusicSettings;

/// <summary>Updates tracked music-control settings with serializable conflict retries.</summary>
/// <param name="factory">Creates independently owned database contexts.</param>
public sealed class GuildMusicControlSettingsRepository<TContext>(IDbContextFactory<TContext> factory)
    : IMusicSettingsRepository where TContext : DbContext
{

    /// <inheritdoc />
    public async Task<GuildMusicControlSettingsRecord> GetAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Set<GuildMusicControlSettingsEntity>().AsNoTracking()
            .Where(item => item.GuildId == guildId)
            .Select(item => new GuildMusicControlSettingsRecord(item.VoteSkipEnabled, item.DjRoleId))
            .SingleOrDefaultAsync(cancellationToken) ?? new(false, null);
    }

    /// <inheritdoc />
    public Task SetVoteSkipAsync(ulong guildId, bool enabled, CancellationToken cancellationToken = default)
    {
        return UpdateAsync(guildId, item => item.VoteSkipEnabled = enabled, cancellationToken);
    }

    /// <inheritdoc />
    public Task SetDjRoleAsync(ulong guildId, ulong? roleId, CancellationToken cancellationToken = default)
    {
        return UpdateAsync(guildId, item => item.DjRoleId = roleId, cancellationToken);
    }

    /// <summary>Changes only the requested tracked fields while retrying competing inserts or updates.</summary>
    private Task UpdateAsync(
        ulong guildId,
        Action<GuildMusicControlSettingsEntity> update,
        CancellationToken cancellationToken)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var item = await db.Set<GuildMusicControlSettingsEntity>().SingleOrDefaultAsync(item => item.GuildId == guildId, token);

            if (item is null)
            {
                item = new GuildMusicControlSettingsEntity { GuildId = guildId };
                db.Set<GuildMusicControlSettingsEntity>().Add(item);
            }

            update(item);
            await db.SaveChangesAsync(token);
        }, cancellationToken);
    }

    public async Task<bool> GetAutoplayAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Set<GuildMusicSettingsEntity>().Where(item => item.GuildId == guildId)
            .Select(item => item.AutoplayEnabled)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task SetAutoplayAsync(ulong guildId, bool enabled, CancellationToken cancellationToken = default)
    {
        return PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var item = await db.Set<GuildMusicSettingsEntity>().SingleOrDefaultAsync(item => item.GuildId == guildId, token);

            if (item is null)
            {
                item = new GuildMusicSettingsEntity { GuildId = guildId };
                db.Set<GuildMusicSettingsEntity>().Add(item);
            }

            item.AutoplayEnabled = enabled;
            await db.SaveChangesAsync(token);
        }, cancellationToken);
    }
}
