using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Reads the current volume without voice validation, a write reservation or database access.</summary>
public sealed class GetVolumeUseCase(
    IPlaybackControlSessions sessions,
    IPlaybackControlTransport transport)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = sessions.CaptureCurrent(guildId);
        if (session is null)
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.Disconnected));
        }

        try
        {
            var percent = transport.GetVolumePercent(session.Player);
            return Task.FromResult(sessions.IsCurrent(session)
                ? new PlaybackControlOutcome(PlaybackControlStatus.Information, VolumePercent: percent)
                : new PlaybackControlOutcome(PlaybackControlStatus.Superseded));
        }
        catch (PlaybackSessionExpiredException)
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.Superseded));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.Failed, Failure: exception));
        }
    }
}
