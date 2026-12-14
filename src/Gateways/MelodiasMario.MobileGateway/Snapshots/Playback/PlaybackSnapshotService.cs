using MelodiasMario.MobileGateway.Mapping;
using MelodiasMario.MobileGateway.Public.Responses.Playback;
using MelodiasMario.MobileGateway.Services.Playback;

namespace MelodiasMario.MobileGateway.Snapshots.Playback;

public sealed class PlaybackSnapshotService(
    IdentityClient identity,
    PlaybackOwnerClient playback,
    RequesterDisplayNameResolver requesterDisplayNameResolver)
{
    public async Task<PlaybackStatusResponse> GetSnapshotAsync(
        ulong guildId,
        ulong? userId = null,
        CancellationToken cancellationToken = default)
    {
        var guild = userId is null ? null : await identity.GetGuildForUserAsync(userId.Value, guildId, cancellationToken);
        var botStatuses = await playback.GetByGuildIdsAsync([guildId], cancellationToken);
        var state = await playback.StateAsync(guildId, cancellationToken);
        var queuedItems = await playback.GetQueuedItemsAsync(guildId, cancellationToken);
        var currentQueueItem = state.QueueItemId is null ? null : (await playback.GetSnapshotItemsAsync(guildId, [state.QueueItemId.Value], cancellationToken)).SingleOrDefault();
        if (currentQueueItem?.GuildId != guildId)
        {
            currentQueueItem = null;
        }

        var requesterName = await requesterDisplayNameResolver.ResolveAsync(
            currentQueueItem?.RequestedBy, currentQueueItem?.RequestedByDisplayName, cancellationToken);
        var currentTrack = state.CurrentTrackIdentifier is null ? null : (await playback.DecodeAsync(guildId, [state.CurrentTrackIdentifier], cancellationToken)).TryMapPlaybackTrack(state.CurrentTrackIdentifier, requesterName);
        if (currentTrack is not null)
        {
            currentTrack = currentTrack with
            {
                PlaybackOperationId = currentQueueItem?.PlaybackOperationId
            };
        }

        var isPaused = currentTrack is not null && state.IsPaused;
        var positionSeconds = currentTrack is null ? 0 : CalculatePositionSeconds(state, currentTrack.Duration);
        var votesFresh = currentTrack is not null
            && state.SkipVotesUpdatedAtUtc >= DateTimeOffset.UtcNow.AddSeconds(-20);
        return new PlaybackStatusResponse(
            guildId.ToString(),
            guild?.Name ?? string.Empty,
            guild is null ? null : GuildResponseMapper.MapGuildIconUrl(guild),
            GuildResponseMapper.MapBotStatus(botStatuses.GetValueOrDefault(guildId)),
            currentTrack,
            currentTrack is not null && !isPaused,
            isPaused,
            positionSeconds,
            queuedItems.Count,
            state.IsRepeating,
            state.IsRepeatingList,
            state.UpdatedAtUtc,
            state.VolumePercent,
            votesFresh ? state.SkipVoteCount : null,
            votesFresh ? state.SkipVotesRequired : null);
    }

    private static int CalculatePositionSeconds(PlaybackStateRecord state, int durationSeconds)
    {
        var positionSeconds = Math.Max(0, state.PositionSeconds);

        if (state is { IsPaused: false, PositionUpdatedAtUtc: { } updatedAtUtc })
        {
            positionSeconds += TrackResponseMapper.ToDurationSeconds(DateTimeOffset.UtcNow - updatedAtUtc);
        }

        return durationSeconds > 0 ? Math.Min(positionSeconds, durationSeconds) : positionSeconds;
    }
}
