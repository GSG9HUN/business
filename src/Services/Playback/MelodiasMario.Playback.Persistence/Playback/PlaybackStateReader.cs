using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Playback;

/// <summary>Reads playback state without bootstrapping a missing guild.</summary>
public sealed class PlaybackStateReader(IDbContextFactory<PlaybackDbContext> factory) : IPlaybackStateReader
{
    /// <inheritdoc />
    public async Task<PlaybackStateRecord?> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var state = await db.GuildPlaybackStates.AsNoTracking()
            .SingleOrDefaultAsync(row => row.GuildId == guildId, cancellationToken);

        return state is null ? null : new PlaybackStateRecord(
            state.GuildId,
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
            state.SkipVotesUpdatedAtUtc
        );
    }
}
