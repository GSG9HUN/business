using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Music.Controls;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.PersistentVoice;

/// <summary>Supplies a Discord join for an authorized voice preference change.</summary>
public sealed class TwentyFourSevenService(
    SetPersistentVoiceUseCase setPersistentVoiceUseCase,
    IPlayerConnectionService playerConnectionService,
    MusicControlSettingsService musicControls)
{
    public Task<TwentyFourSevenSettingsRecord?> GetAsync(ulong guildId, CancellationToken cancellationToken) =>
        setPersistentVoiceUseCase.ExecuteAsync(guildId, null, null, null, null, cancellationToken);

    public Task<TwentyFourSevenSettingsRecord?> DisableAsync(ulong guildId, CancellationToken cancellationToken) =>
        setPersistentVoiceUseCase.ExecuteAsync(guildId, false, null, null, null, cancellationToken);

    public async Task<TwentyFourSevenSettingsRecord?> SetAsync(IDiscordMessage message, bool enabled,
        IDiscordChannel? voiceChannel, CancellationToken cancellationToken)
    {
        var guildId = message.Channel.Guild.Id;
        if (enabled && voiceChannel?.Guild.Id != guildId)
        {
            return null;
        }

        var saved = await setPersistentVoiceUseCase.ExecuteAsync(guildId, enabled, voiceChannel?.Id, message.Channel.Id,
            async token =>
            {
                var joined = await playerConnectionService.TryJoinAndValidateAsync(message, voiceChannel, token);
                return joined.isValid && joined.guildId == guildId ? joined.connection?.VoiceChannelId : null;
            }, cancellationToken);
        if (saved?.IsEnabled == true)
        {
            musicControls.CancelEmptyCountdown(guildId);
        }

        return saved;
    }
}
