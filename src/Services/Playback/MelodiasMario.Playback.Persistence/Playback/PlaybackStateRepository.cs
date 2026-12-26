using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Realtime.Payloads;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Playback;

/// <summary>
/// Reads and mutates playback state state using short-lived contexts from the injected EF factory.
/// </summary>
/// <param name = "dbContextFactory">The injected factory used to create a fresh context for each operation or transaction attempt.</param>
public class PlaybackStateRepository(IDbContextFactory<PlaybackDbContext> dbContextFactory) : IPlaybackStateRepository
{

    /// <inheritdoc/>
    public async Task SetSkipVotesAsync(ulong guildId, long queueItemId, int? count, int? required, CancellationToken cancellationToken = default)
    {
        if (count.HasValue != required.HasValue || count < 0 || required < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var state = await dbContext.GuildPlaybackStates.FirstOrDefaultAsync(playbackState => playbackState.GuildId == guildId, cancellationToken);

            if (state is null || state.QueueItemId != queueItemId || state.CurrentTrackIdentifier is null)
            {
                return;
            }

            var changed = state.SkipVoteCount != count || state.SkipVotesRequired != required || state.SkipVotesUpdatedAtUtc < DateTimeOffset.UtcNow.AddSeconds(-20);

            state.SkipVoteCount = count;
            state.SkipVotesRequired = required;
            state.SkipVotesUpdatedAtUtc = count.HasValue ? DateTimeOffset.UtcNow : null;

            await dbContext.SaveChangesAsync(cancellationToken);

            if (changed)
            {
                await PlaybackRealtimeNotifier.NotifySnapshotAsync(dbContext, guildId, MobileRealtimeEventNames.PlaybackSnapshotChanged, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task SetAudioEffectsAsync(ulong guildId, string? audioEffectsJson, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);
            var state = await dbContext.GuildPlaybackStates.FirstOrDefaultAsync(playbackState => playbackState.GuildId == guildId, cancellationToken);

            if (state is null)
            {
                state = new GuildPlaybackStateEntity { GuildId = guildId };
                dbContext.GuildPlaybackStates.Add(state);
            }

            if (state.AudioEffectsJson == audioEffectsJson)
            {
                return;
            }

            state.AudioEffectsJson = audioEffectsJson;
            state.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);
            await PlaybackRealtimeNotifier.NotifyAudioEffectsUpdatedAsync(dbContext, guildId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task SetVolumePercentAsync(ulong guildId, int volumePercent, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(volumePercent, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(volumePercent, 200);

        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);

            var state = await dbContext.GuildPlaybackStates
                .FirstOrDefaultAsync(playbackState => playbackState.GuildId == guildId, cancellationToken);

            if (state is null)
            {
                state = new GuildPlaybackStateEntity
                {
                    GuildId = guildId
                };

                dbContext.GuildPlaybackStates.Add(state);
            }

            state.VolumePercent = volumePercent;
            state.UpdatedAtUtc = DateTimeOffset.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            var payload = new VolumeChangedPayload(VolumePercent: volumePercent);

            await PlaybackRealtimeNotifier.NotifyVolumeChangedAsync(dbContext, guildId, payload, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task<PlaybackStateRecord> GetOrCreateAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);

        var state = await dbContext.GuildPlaybackStates.AsNoTracking()
            .FirstOrDefaultAsync(s => s.GuildId == guildId, cancellationToken);

        if (state is null)
        {
            var now = DateTimeOffset.UtcNow;
            state = new GuildPlaybackStateEntity
            {
                GuildId = guildId,
                IsRepeating = false,
                IsRepeatingList = false,
                IsPaused = false,
                PositionSeconds = 0,
                PositionUpdatedAtUtc = null,
                CurrentTrackIdentifier = null,
                UpdatedAtUtc = now
            };
            dbContext.GuildPlaybackStates.Add(state);

            var inserted = await PostgreSqlConcurrencyHelper.SaveChangesIgnoringUniqueViolationAsync(dbContext, cancellationToken);

            if (!inserted)
            {
                state = await dbContext.GuildPlaybackStates.AsNoTracking()
                    .FirstAsync(s => s.GuildId == guildId, cancellationToken);
            }
        }

        return new PlaybackStateRecord(
            guildId,
            state.IsRepeating,
            state.IsRepeatingList,
            state.CurrentTrackIdentifier,
            state.QueueItemId,
            state.UpdatedAtUtc,
            state.IsPaused,
            state.PositionSeconds,
            state.PositionUpdatedAtUtc,
            state.VolumePercent,
            state.AudioEffectsJson,
            state.SkipVoteCount,
            state.SkipVotesRequired,
            state.SkipVotesUpdatedAtUtc);
    }

    /// <inheritdoc/>
    public async Task SetCurrentTrackAsync(ulong guildId, string? trackIdentifier, long? queueItemId, string? realtimeEventName = null, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);

            var state = await dbContext.GuildPlaybackStates.FirstOrDefaultAsync(s => s.GuildId == guildId, cancellationToken);

            if (state is null)
            {
                state = new GuildPlaybackStateEntity
                {
                    GuildId = guildId,
                    IsRepeating = false,
                    IsRepeatingList = false,
                    IsPaused = false,
                    PositionSeconds = 0,
                    PositionUpdatedAtUtc = trackIdentifier is null ? null : DateTimeOffset.UtcNow,
                    CurrentTrackIdentifier = trackIdentifier,
                    QueueItemId = queueItemId,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.GuildPlaybackStates.Add(state);
            }
            else
            {
                ApplyCurrentTrack(state, trackIdentifier, queueItemId);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await PlaybackRealtimeNotifier.NotifySnapshotAsync(dbContext, guildId, realtimeEventName ?? GetCurrentTrackEventName(trackIdentifier), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task SetPlaybackPositionAsync(ulong guildId, TimeSpan position, bool isPaused, string? realtimeEventName = null, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await dbContext.EnsureGuildExistsAsync(guildId, cancellationToken);

            var state = await dbContext.GuildPlaybackStates
                .FirstOrDefaultAsync(playbackState => playbackState.GuildId == guildId, cancellationToken);

            if (state is null)
            {
                state = new GuildPlaybackStateEntity
                {
                    GuildId = guildId,
                    IsRepeating = false,
                    IsRepeatingList = false
                };

                dbContext.GuildPlaybackStates.Add(state);
            }

            ApplyPlaybackPosition(state, position, isPaused);

            await dbContext.SaveChangesAsync(cancellationToken);

            // A background checkpoint has no associated user action.
            if (realtimeEventName is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var payload = await CreatePlaybackStatePayloadAsync(dbContext, state, cancellationToken);

            if (payload is null)
            {
                var snapshotName = realtimeEventName == MobileRealtimeEventNames.PlaybackRestarted
                        ? MobileRealtimeEventNames.PlaybackRestarted
                        : MobileRealtimeEventNames.PlaybackSnapshotChanged;

                await PlaybackRealtimeNotifier.NotifySnapshotAsync(dbContext, guildId, snapshotName, cancellationToken);
            }
            else
            {
                await PublishPositionChangeAsync(dbContext, guildId, realtimeEventName, payload, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception operationException)
        {
            await TransactionCleanup.TryRollbackAsync(transaction, operationException);
            throw;
        }
    }

    private static Task PublishPositionChangeAsync(PlaybackDbContext dbContext, ulong guildId, string eventName, PlaybackStateChangedPayload payload, CancellationToken cancellationToken)
    {
        return eventName switch
        {
            MobileRealtimeEventNames.PlaybackRestarted =>
                PlaybackRealtimeNotifier.NotifyRestartedAsync(dbContext, guildId, payload, cancellationToken),

            MobileRealtimeEventNames.PlaybackPositionChanged =>
                PlaybackRealtimeNotifier.NotifyPositionChangedAsync(dbContext, guildId, payload, cancellationToken),

            MobileRealtimeEventNames.PlaybackPaused
                when payload.IsPaused =>
                PlaybackRealtimeNotifier.NotifyPauseStateChangedAsync(dbContext, guildId, payload, cancellationToken),

            MobileRealtimeEventNames.PlaybackResumed
                when !payload.IsPaused =>
                PlaybackRealtimeNotifier.NotifyPauseStateChangedAsync(dbContext, guildId, payload, cancellationToken),

            _ => throw new ArgumentException("Unexpected playback position event.", nameof(eventName))
        };
    }
    /// <inheritdoc />
    public async Task InvalidateAllAudioEffectsAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var updatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.GuildPlaybackStates.Where(state => state.AudioEffectsJson != null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(state => state.AudioEffectsJson, (string?)null)
                    .SetProperty(state => state.UpdatedAtUtc, updatedAtUtc),
                cancellationToken);
    }

    /// <summary>
    /// Selects the realtime event for starting, replacing, or clearing the current track.
    /// </summary>
    /// <param name = "trackIdentifier">The encoded source-track identity stored independently of any runtime player.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    private static string GetCurrentTrackEventName(string? trackIdentifier)
    {
        return trackIdentifier is null ? MobileRealtimeEventNames.PlaybackStopped : MobileRealtimeEventNames.CurrentTrackChanged;
    }

    /// <summary>
    /// Updates current-track and queue-item identity, resetting associated playback progress when required.
    /// </summary>
    /// <param name = "state">The state value used by this storage contract.</param>
    /// <param name = "trackIdentifier">The encoded source-track identity stored independently of any runtime player.</param>
    /// <param name = "queueItemId">The durable queue-item identifier, when a specific item is required.</param>
    private static void ApplyCurrentTrack(GuildPlaybackStateEntity state, string? trackIdentifier, long? queueItemId)
    {
        state.SkipVoteCount = null;
        state.SkipVotesRequired = null;
        state.SkipVotesUpdatedAtUtc = null;
        state.CurrentTrackIdentifier = trackIdentifier;
        state.QueueItemId = queueItemId;
        state.IsPaused = false;
        state.PositionSeconds = 0;
        state.PositionUpdatedAtUtc = trackIdentifier is null ? null : DateTimeOffset.UtcNow;
        state.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Stores the normalized playback position, pause state, and position timestamps.
    /// </summary>
    /// <param name = "state">The state value used by this storage contract.</param>
    /// <param name = "position">The position value used by this storage contract.</param>
    /// <param name = "isPaused">The is paused value used by this storage contract.</param>
    private static void ApplyPlaybackPosition(GuildPlaybackStateEntity state, TimeSpan position, bool isPaused)
    {
        state.IsPaused = isPaused;
        state.PositionSeconds = ToPositionSeconds(position);
        state.PositionUpdatedAtUtc = DateTimeOffset.UtcNow;
        state.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Converts playback time to the nonnegative persisted seconds representation.
    /// </summary>
    /// <param name = "position">The position value used by this storage contract.</param>
    /// <returns>The mapped, normalized, or configured value described above.</returns>
    private static int ToPositionSeconds(TimeSpan position)
    {
        if (position <= TimeSpan.Zero)
        {
            return 0;
        }

        return position.TotalSeconds >= int.MaxValue ? int.MaxValue : (int)position.TotalSeconds;
    }

    private static async Task<PlaybackStateChangedPayload?> CreatePlaybackStatePayloadAsync(PlaybackDbContext dbContext, GuildPlaybackStateEntity state, CancellationToken cancellationToken)
    {
        if (state.QueueItemId is not { } queueItemId
            || state.PositionUpdatedAtUtc is not { } updatedAtUtc
            || state.CurrentTrackIdentifier is null)
        {
            return null;
        }

        var operationId = await dbContext.GuildQueueItems
            .AsNoTracking()
            .Where(item => item.GuildId == state.GuildId && item.Id == queueItemId)
            .Select(item => item.PlaybackOperationId)
            .SingleOrDefaultAsync(cancellationToken);

        if (operationId is null || operationId == Guid.Empty)
        {
            return null;
        }

        return new PlaybackStateChangedPayload(
            PlaybackOperationId: operationId.Value,
            IsPaused: state.IsPaused,
            PositionSeconds: state.PositionSeconds,
            PositionUpdatedAtUtc: updatedAtUtc
        );
    }
}
