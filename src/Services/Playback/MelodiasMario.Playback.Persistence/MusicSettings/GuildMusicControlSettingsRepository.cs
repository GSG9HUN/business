using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.MusicSettings;

/// <summary>Updates tracked music-control settings with serializable conflict retries.</summary>
/// <param name="factory">Creates independently owned database contexts.</param>
public sealed class GuildMusicControlSettingsRepository(IDbContextFactory<PlaybackDbContext> factory)
    : IMusicSettingsRepository
{

    /// <inheritdoc />
    public async Task<GuildMusicControlSettingsRecord> GetAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.GuildMusicControlSettings.AsNoTracking()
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
            var item = await db.GuildMusicControlSettings.SingleOrDefaultAsync(item => item.GuildId == guildId, token);

            if (item is null)
            {
                item = new GuildMusicControlSettingsEntity { GuildId = guildId };
                db.GuildMusicControlSettings.Add(item);
            }

            update(item);
            if (db.ChangeTracker.HasChanges())
            {
                await db.SaveChangesAsync(token);

                await PlaybackRealtimeNotifier.NotifyServerSettingsUpdatedAsync(db, guildId, token);
            }
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> GetAutoplayAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.GuildMusicSettings.AsNoTracking()
            .Where(item => item.GuildId == guildId)
            .Select(item => item.AutoplayEnabled)
            .SingleOrDefaultAsync(cancellationToken);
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

            if (db.ChangeTracker.HasChanges())
            {
                await db.SaveChangesAsync(token);

                await PlaybackRealtimeNotifier.NotifyServerSettingsUpdatedAsync(db, guildId, token);
            }
        }, cancellationToken);
    }
}
