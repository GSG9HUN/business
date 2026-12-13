using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.MusicSettings.Models;

namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

public sealed class GetGuildSettingsUseCase(
    IGuildSettingsAccess discord,
    IPersistentVoiceRepository persistentVoiceRepository,
    IMusicSettingsRepository musicSettingsRepository) : IGuildSettingsReader
{
    public async Task<GuildSettingsSnapshot> ExecuteAsync(ulong guildId, ulong userId, CancellationToken cancellationToken)
    {
        var access = await discord.ReadAsync(guildId, userId, cancellationToken);
        var voice = await persistentVoiceRepository.GetTwentyFourSevenSettingsAsync(guildId, cancellationToken);
        var controls = await musicSettingsRepository.GetAsync(guildId, cancellationToken);
        var autoplay = await musicSettingsRepository.GetAutoplayAsync(guildId, cancellationToken);
        return new(access, voice.IsEnabled, autoplay, controls);
    }
}
