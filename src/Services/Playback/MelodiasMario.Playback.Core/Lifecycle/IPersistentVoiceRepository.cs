using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>
/// Owns persistent voice preferences. Disabling the mode preserves the preferred channels.
/// </summary>
public interface IPersistentVoiceRepository
{
    Task<TwentyFourSevenSettingsRecord> GetTwentyFourSevenSettingsAsync(
        ulong guildId,
        CancellationToken cancellationToken = default);

    Task SetTwentyFourSevenSettingsAsync(
        ulong guildId,
        bool enabled,
        ulong? voiceChannelId,
        ulong? textChannelId,
        CancellationToken cancellationToken = default);
}
