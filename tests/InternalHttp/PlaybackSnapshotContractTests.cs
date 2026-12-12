using System.Text.Json;
using MelodiasMario.Playback.Contracts.PlaybackSnapshot.V1;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Host.PlaybackSnapshot;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class PlaybackSnapshotContractTests
{
    [Fact]
    public void LiveTrackRoundTripsWithoutRuntimeIdentityOrDuration()
    {
        var track = new CurrentTrackSnapshot(Guid.NewGuid(), "Artist", "Song", TimeSpan.FromSeconds(7),
            TimeSpan.Zero, true, 85);
        var outcome = new PlaybackControlOutcome(PlaybackControlStatus.Information, track);

        var snapshot = PlaybackSnapshotMapper.Map(new PlaybackSnapshotRequest(42), outcome);
        var json = JsonSerializer.Serialize(snapshot, JsonSerializerOptions.Web);

        Assert.DoesNotContain(track.Identity.ToString(), json);
        Assert.Equal(7000L, snapshot.Track?.PositionMilliseconds);
        Assert.Null(snapshot.Track?.DurationMilliseconds);
        Assert.Equal(snapshot, JsonSerializer.Deserialize<PlaybackSnapshotResponse>(json, JsonSerializerOptions.Web));
    }

    [Fact]
    public void FailedReadCannotMasqueradeAsEmptyPlayback()
    {
        var request = new PlaybackSnapshotRequest(42);
        var empty = PlaybackSnapshotMapper.Map(request, new PlaybackControlOutcome(PlaybackControlStatus.NoTrack));

        Assert.Null(empty.Track);
        Assert.Throws<InvalidOperationException>(() =>
            PlaybackSnapshotMapper.Map(request, new PlaybackControlOutcome(PlaybackControlStatus.Superseded)));
    }
}
