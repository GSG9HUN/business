using MelodiasMario.Playback.Contracts.PlaybackSnapshot.V1;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Host.PlaybackSnapshot;

/// <summary>Maps successful reads without disclosing SDK handles, local track tokens or exceptions.</summary>
public static class PlaybackSnapshotMapper
{
    public static PlaybackSnapshotResponse Map(PlaybackSnapshotRequest request, PlaybackControlOutcome outcome)
    {
        if (outcome.Status == PlaybackControlStatus.NoTrack)
        {
            return new PlaybackSnapshotResponse(request.GuildId, null);
        }

        if (outcome.Status != PlaybackControlStatus.Information || outcome.Track is not { } track)
        {
            throw new InvalidOperationException("Only a completed current-track query can produce a snapshot.");
        }

        return new PlaybackSnapshotResponse(request.GuildId, new PlaybackTrack(
            track.Author, track.Title, (long)track.Position.TotalMilliseconds,
            track.IsLiveStream ? null : (long)track.Duration.TotalMilliseconds, track.VolumePercent));
    }
}
