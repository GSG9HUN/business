namespace MelodiasMario.Playback.Core.Playback;

/// <summary>
/// Records acknowledged player changes and their associated realtime events.
/// </summary>
public interface IPlaybackControlPersistence
{
    Task SaveAudioEffectsAsync(ulong guildId, string? definition, CancellationToken cancellationToken);

    Task SaveRestartAsync(ulong guildId, bool paused, CancellationToken cancellationToken);

    Task SaveSeekAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken);

    Task SavePositionAsync(ulong guildId, TimeSpan position, bool paused, CancellationToken cancellationToken);

    Task SaveVolumeAsync(ulong guildId, int percent, CancellationToken cancellationToken);
}
