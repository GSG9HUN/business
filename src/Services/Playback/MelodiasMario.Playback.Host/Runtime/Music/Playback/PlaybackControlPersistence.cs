using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.Playback;
using MelodiasMario.Playback.Core.Playback;

namespace DC_bot.Service.Music.Playback;

/// <summary>Maps the confirmed action to the existing playback repository and mobile event contract.</summary>
public sealed class PlaybackControlPersistence(IPlaybackStateRepository playbackStateRepository) : IPlaybackControlPersistence
{
    public Task SaveAudioEffectsAsync(ulong guildId, string? definition, CancellationToken cancellationToken) =>
        playbackStateRepository.SetAudioEffectsAsync(guildId, definition, cancellationToken);

    public Task SaveSeekAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken) =>
        playbackStateRepository.SetPlaybackPositionAsync(guildId, position, paused,
            MobileRealtimeEventNames.PlaybackPositionChanged, cancellationToken);

    public Task SavePositionAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken) =>
        playbackStateRepository.SetPlaybackPositionAsync(guildId, position, paused,
            paused ? MobileRealtimeEventNames.PlaybackPaused : MobileRealtimeEventNames.PlaybackResumed, cancellationToken);

    public Task SaveVolumeAsync(ulong guildId, int percent, CancellationToken cancellationToken) =>
        playbackStateRepository.SetVolumePercentAsync(guildId, percent, cancellationToken);
}
