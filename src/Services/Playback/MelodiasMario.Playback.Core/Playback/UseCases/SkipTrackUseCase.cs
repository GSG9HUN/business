using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Playback.UseCases;

/// <summary>Stops a validated occurrence once. A null result means the voting policy handled this request.</summary>
public sealed class SkipTrackUseCase(
    IPlaybackStartSessions sessions,
    IPlaybackControlTransport transport,
    TrackStarter trackStarter,
    HandleTrackEndedUseCase handleTrackEndedUseCase)
{
    public async Task<PlaybackControlOutcome?> ExecuteAsync(PlaybackSession session, Func<ulong?> voiceChannel,
        Guid? expectedAttempt, Func<CancellationToken, Task<bool>> authorize, IPlaybackContinuationContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reservation = sessions.ReserveControl(session, "Skip");
        PlaybackOccurrence stopped;
        try
        {
            if (transport.GetVoiceChannelId(session.Player) != voiceChannel())
            {
                return new(PlaybackControlStatus.WrongVoiceChannel);
            }

            var track = transport.ReadTrack(session.Player);
            var occurrence = sessions.GetReadyOccurrence(session);
            if (expectedAttempt.HasValue && occurrence?.AttemptId != expectedAttempt)
            {
                return new(PlaybackControlStatus.Superseded);
            }

            if (track is null && sessions.GetReadyAttemptId(session) is null)
            {
                var next = await trackStarter.StartAsync(new(session, Guid.NewGuid(), PlaybackStartReason.QueueNext,
                    Reservation: reservation), context.Feedback, cancellationToken);
                return Map(next.Status, false);
            }

            if (track is null || occurrence is null)
            {
                return new(PlaybackControlStatus.Superseded);
            }

            stopped = occurrence.Value;
            var approved = await authorize(cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (sessions.GetReadyOccurrence(session) != stopped)
            {
                return new(PlaybackControlStatus.Superseded);
            }

            if (!approved)
            {
                return null;
            }

            var dispatched = false;
            try
            {
                var result = await sessions.RunTransportAsync(session, async () =>
                {
                    if (transport.GetVoiceChannelId(session.Player) != voiceChannel())
                    {
                        return PlaybackControlStatus.WrongVoiceChannel;
                    }

                    if (transport.ReadTrack(session.Player)?.Identity != track.Identity || sessions.GetReadyOccurrence(session) != stopped)
                    {
                        return PlaybackControlStatus.Superseded;
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    dispatched = true;
                    await transport.StopAsync(session.Player, cancellationToken);
                    return PlaybackControlStatus.Applied;
                });
                if (result != PlaybackControlStatus.Applied)
                {
                    return new(result);
                }
            }
            catch (Exception exception) when (dispatched)
            {
                sessions.MarkStopUncertain(session, stopped);
                return new(PlaybackControlStatus.OutcomeUnknown, Failure: exception);
            }

            if (!sessions.TryConfirmStop(session, stopped))
            {
                return new(PlaybackControlStatus.Superseded);
            }
        }
        finally
        {
            // Continuation acquires the same guild reservation.
            sessions.ReleaseControl(reservation);
        }

        var continuation = await handleTrackEndedUseCase.ExecuteAsync(session, stopped,
            PlaybackEndReason.Stopped, context, CancellationToken.None);
        return continuation is null ? new(PlaybackControlStatus.Superseded) : Map(continuation.Status, true);
    }

    private static PlaybackControlOutcome Map(PlaybackStartStatus status, bool stopped) => new(status switch
    {
        PlaybackStartStatus.Empty => stopped ? PlaybackControlStatus.Applied : PlaybackControlStatus.NoTrack,
        PlaybackStartStatus.Started => PlaybackControlStatus.Applied,
        PlaybackStartStatus.StartedStatePending => PlaybackControlStatus.PersistencePending,
        PlaybackStartStatus.Unknown => PlaybackControlStatus.OutcomeUnknown,
        PlaybackStartStatus.Busy => PlaybackControlStatus.Busy,
        PlaybackStartStatus.Superseded => PlaybackControlStatus.Superseded,
        _ => PlaybackControlStatus.Failed
    });
}
