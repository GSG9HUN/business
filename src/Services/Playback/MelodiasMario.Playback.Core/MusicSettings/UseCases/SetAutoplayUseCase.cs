using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

/// <summary>Discord autoplay changes require a current shared voice channel. Status is read-only.</summary>
public sealed class SetAutoplayUseCase(
    IMusicSettingsRepository musicSettingsRepository,
    IPlaybackControlSessions sessions,
    IPlaybackControlTransport transport)
{
    public async Task<(bool? Enabled, bool Changed, bool Invalid)> ExecuteAsync(ulong guildId, string arguments,
        Func<CancellationToken, Task<ulong?>> getVoiceChannel, Action<ulong> invalidate, CancellationToken cancellationToken)
    {
        var value = arguments.Trim().ToLowerInvariant();
        if (value is "" or "status")
        {
            return (await musicSettingsRepository.GetAutoplayAsync(guildId, cancellationToken), false, false);
        }

        if (value is not ("on" or "off"))
        {
            return (null, false, true);
        }

        var channel = await getVoiceChannel(cancellationToken);
        var session = sessions.CaptureCurrent(guildId);
        if (session is null || channel is null or 0 || transport.GetVoiceChannelId(session.Player) != channel)
        {
            return (null, false, false);
        }

        var reservation = sessions.ReserveControl(session, "AutoplaySetting");
        try
        {
            sessions.ValidateControl(session, reservation);
            await musicSettingsRepository.SetAutoplayAsync(guildId, value == "on", cancellationToken);
            invalidate(guildId);
            return (value == "on", true, false);
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }
}
