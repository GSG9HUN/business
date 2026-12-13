using DC_bot.Entities.Playback;
using DC_bot.Repositories.Playback;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Playback;

/// <summary>Serializes repeat decisions, legacy snapshots and realtime publication with the active batch.</summary>
public sealed class RepeatListRepository<TContext>(IDbContextFactory<TContext> factory) : IRepeatModeRepository
    where TContext : DbContext, IQueueDbContext
{
    private const int FreeSnapshotLimit = 50;

    public async Task<RepeatMode> GetAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.GuildPlaybackStates.Where(s => s.GuildId == guildId)
            .Select(s => s.IsRepeating ? RepeatMode.One : s.IsRepeatingList ? RepeatMode.All : RepeatMode.None)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<RepeatChangeResult> ChangeAsync(ulong guildId, RepeatMode mode, bool toggle, CancellationToken cancellationToken) =>
        PostgreSqlConcurrencyHelper.ExecuteInSerializableTransactionWithRetryAsync(factory, async (db, token) =>
        {
            var state = await db.GuildPlaybackStates.SingleOrDefaultAsync(s => s.GuildId == guildId, token);
            var active = state?.IsRepeating == true ? RepeatMode.One : state?.IsRepeatingList == true ? RepeatMode.All : RepeatMode.None;
            if (toggle && active != RepeatMode.None && active != mode)
            {
                return RepeatChangeResult.Conflict;
            }

            var target = toggle && active == mode ? RepeatMode.None : mode;
            if (toggle && target == RepeatMode.All)
            {
                var batch = await QueueBatchStore.GetActiveAsync(db, guildId, create: false, token);
                if (batch is null || !await QueueBatchStore.HasActiveItemsAsync(db, batch.Id, token))
                {
                    return RepeatChangeResult.Empty;
                }

                state ??= await db.GuildPlaybackStates.SingleAsync(s => s.GuildId == guildId, token);
            }

            if (state is null)
            {
                await db.EnsureGuildExistsAsync(guildId, token);
                state = new GuildPlaybackStateEntity { GuildId = guildId };
                db.GuildPlaybackStates.Add(state);
            }

            // Explicit API requests retain the legacy snapshot for pre-batch playback and rollback.
            if (!toggle || target != RepeatMode.All)
            {
                await db.GuildRepeatListItems.Where(row => row.GuildId == guildId).ExecuteDeleteAsync(token);
                if (target == RepeatMode.All)
                {
                    await SaveSnapshotAsync(db, state, token);
                }
            }

            state.IsRepeating = target == RepeatMode.One;
            state.IsRepeatingList = target == RepeatMode.All;
            state.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(token);
            await PlaybackRealtimeNotifier.NotifyPlaybackUpdatedAsync(db, guildId, QueueEventNames.RepeatModeChanged, token);
            return target switch
            {
                RepeatMode.One => RepeatChangeResult.TrackEnabled,
                RepeatMode.All => RepeatChangeResult.ListEnabled,
                _ => RepeatChangeResult.Disabled
            };
        }, cancellationToken);

    private static async Task SaveSnapshotAsync(TContext db, GuildPlaybackStateEntity state, CancellationToken token)
    {
        var tracks = await db.GuildQueueItems.Where(row => row.GuildId == state.GuildId
                && (row.State == QueueItemState.Queued || row.State == QueueItemState.Starting))
            .OrderBy(row => row.Position).ThenBy(row => row.Id).Select(row => row.TrackIdentifier).ToListAsync(token);
        if (!string.IsNullOrWhiteSpace(state.CurrentTrackIdentifier))
        {
            tracks.Insert(0, state.CurrentTrackIdentifier);
        }

        if (tracks.Count > FreeSnapshotLimit && !await db.IsPremiumAsync(state.GuildId, token))
        {
            throw new InvalidOperationException($"Repeat list cannot contain more than {FreeSnapshotLimit} tracks.");
        }

        var now = DateTimeOffset.UtcNow;
        db.GuildRepeatListItems.AddRange(tracks.Select((track, index) => new GuildRepeatListItemEntity
        {
            GuildId = state.GuildId,
            Position = index,
            TrackIdentifier = track,
            AddedAtUtc = now
        }));
    }
}
