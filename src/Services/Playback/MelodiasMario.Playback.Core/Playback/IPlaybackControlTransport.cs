using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Reads or changes the live player identified by an opaque binding.</summary>
public interface IPlaybackControlTransport
{
    ulong GetVoiceChannelId(PlayerHandle player);
    CurrentTrackSnapshot? ReadTrack(PlayerHandle player);
    float GetVolumePercent(PlayerHandle player);
    ValueTask StopAsync(PlayerHandle player, CancellationToken cancellationToken);
    ValueTask SeekAsync(PlayerHandle player, TimeSpan position, CancellationToken cancellationToken);
    ValueTask SetPausedAsync(PlayerHandle player, bool paused, CancellationToken cancellationToken);
    Task<bool> TrySetVolumeAsync(PlayerHandle player, float volume, CancellationToken cancellationToken);
}
