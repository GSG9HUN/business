using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

/// <summary>Restores only confirmed filters while the replacement binding is still joining.</summary>
public sealed class RestoreAudioEffectsUseCase(
    PlaybackSessionStore<PlaybackFilterState> sessions,
    IAudioEffectsTransport transport,
    IPlaybackControlPersistence persistence,
    IAudioEffectCodec codec)
{
    public async Task ExecuteAsync(PlayerHandle player, CancellationToken cancellationToken)
    {
        await persistence.SaveAudioEffectsAsync(player.GuildId, null, cancellationToken);
        var confirmed = sessions.GetConfirmedFilters(player.GuildId);
        if (confirmed is null)
        {
            return;
        }

        var supported = await transport.GetSupportedFiltersAsync(player, cancellationToken);
        if (!confirmed.ConfiguredNames().All(supported.Contains))
        {
            throw new InvalidOperationException("The replacement node does not support the confirmed filters.");
        }

        transport.Stage(player, confirmed);
        await transport.CommitAsync(player, cancellationToken);
        var observed = await transport.ReadAsync(player, cancellationToken);
        if (!codec.Matches(confirmed, observed.State))
        {
            throw new InvalidOperationException("The replacement node did not restore the confirmed filters.");
        }

        sessions.ConfirmRecoveredFilters(player, observed.State);
        await persistence.SaveAudioEffectsAsync(player.GuildId, codec.Serialize(observed.State), cancellationToken);
    }
}
