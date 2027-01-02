using System.Linq.Expressions;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Persistence.Database;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Playback;

/// <summary>Reads playback state without bootstrapping a missing guild.</summary>
public sealed class PlaybackStateReader(IDbContextFactory<PlaybackDbContext> factory) : IPlaybackStateReader
{
    /// <summary>Shares the read projection with the guild state initialization path.</summary>
    internal static readonly Expression<Func<GuildPlaybackStateEntity, PlaybackStateRecord>> Projection = state =>
        new PlaybackStateRecord(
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

    internal static readonly Func<GuildPlaybackStateEntity, PlaybackStateRecord> ToRecord = Projection.Compile();

    /// <inheritdoc />
    public async Task<PlaybackStateRecord?> StateAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.GuildPlaybackStates.AsNoTracking()
            .Where(state => state.GuildId == guildId)
            .Select(Projection)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
