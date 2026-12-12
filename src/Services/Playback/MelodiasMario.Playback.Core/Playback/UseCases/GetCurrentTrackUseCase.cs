using MelodiasMario.Playback.Core.Lifecycle.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Reads the current track without voice validation, a write reservation or database access.</summary>
public sealed class GetCurrentTrackUseCase(
    IPlaybackControlSessions sessions,
    IPlaybackControlTransport transport)
{
    public Task<PlaybackControlOutcome> ExecuteAsync(ulong guildId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = sessions.CaptureCurrent(guildId);
        if (session is null)
        {
            return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.NoTrack));
        }

        try
        {
            var attempt = sessions.GetReadyAttemptId(session);
            var track = transport.ReadTrack(session.Player);
            if (!sessions.IsCurrent(session) || sessions.GetReadyAttemptId(session) != attempt)
            {
                return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.Superseded));
            }

            return Task.FromResult(track is null
                ? new PlaybackControlOutcome(PlaybackControlStatus.NoTrack)
                : new PlaybackControlOutcome(PlaybackControlStatus.Information, track));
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
