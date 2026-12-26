using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

/// <summary>
/// Maps confirmed playback actions to the persistence
/// and mobile realtime contracts.
/// </summary>
public sealed class PlaybackControlPersistence(
    IPlaybackStateRepository playbackStateRepository)
    : IPlaybackControlPersistence
{
    public Task SaveAudioEffectsAsync(ulong guildId, string? definition, CancellationToken cancellationToken) =>
        playbackStateRepository.SetAudioEffectsAsync(guildId, definition, cancellationToken);

    public Task SaveRestartAsync(ulong guildId, bool paused, CancellationToken cancellationToken) =>
        playbackStateRepository.SetPlaybackPositionAsync(guildId, TimeSpan.Zero, paused, MobileRealtimeEventNames.PlaybackRestarted, cancellationToken);

    public Task SaveSeekAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken) =>
        playbackStateRepository.SetPlaybackPositionAsync(guildId, position, paused, MobileRealtimeEventNames.PlaybackPositionChanged, cancellationToken);

    public Task SavePositionAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken) =>
        playbackStateRepository.SetPlaybackPositionAsync(guildId, position, paused, paused ? MobileRealtimeEventNames.PlaybackPaused : MobileRealtimeEventNames.PlaybackResumed, cancellationToken);

    public Task SaveVolumeAsync(ulong guildId, int percent, CancellationToken cancellationToken) =>
        playbackStateRepository.SetVolumePercentAsync(guildId, percent, cancellationToken);
}
