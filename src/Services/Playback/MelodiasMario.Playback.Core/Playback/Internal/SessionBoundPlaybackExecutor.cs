using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Holds the same exclusive reservation across remote acknowledgement and the storage fence.</summary>
public sealed class SessionBoundPlaybackExecutor(
    IPlaybackControlSessions sessions,
    IPlaybackSessionValidator sessionValidator,
    IPlaybackControlTransport transport,
    IPlaybackControlPersistence persistence)
{
    internal Task<PlaybackControlOutcome> SetPausedAsync(
        PlaybackControlTarget target, bool paused, CancellationToken cancellationToken) =>
        ExecuteAsync(target, paused ? "Pause" : "Resume", async session =>
        {
            var track = transport.ReadTrack(session.Player);
            if (track is null)
            {
                return new PlaybackControlOutcome(PlaybackControlStatus.NoTrack);
            }

            await transport.SetPausedAsync(session.Player, paused, cancellationToken).ConfigureAwait(false);
            var updated = transport.ReadTrack(session.Player);
            if (updated?.Identity != track.Identity)
            {
                return new PlaybackControlOutcome(PlaybackControlStatus.Superseded);
            }

            return new PlaybackControlOutcome(PlaybackControlStatus.Applied, updated);
        }, (session, result) => persistence.SavePositionAsync(
            session.GuildId, result.Track!.Position, paused, cancellationToken), cancellationToken);

    internal Task<PlaybackControlOutcome> SetVolumeAsync(
        PlaybackControlTarget target, int percent, CancellationToken cancellationToken) =>
        ExecuteAsync(target, "Volume", async session =>
        {
            var applied = await transport.TrySetVolumeAsync(session.Player, percent / 100f, cancellationToken)
                .ConfigureAwait(false);
            return applied
                ? new PlaybackControlOutcome(PlaybackControlStatus.Applied, VolumePercent: percent)
                : new PlaybackControlOutcome(PlaybackControlStatus.Unsupported);
        }, (session, _) =>
        {
            sessions.RememberConfirmedVolume(session, percent / 100f);
            return persistence.SaveVolumeAsync(session.GuildId, percent, cancellationToken);
        }, cancellationToken);

    internal async Task<PlaybackControlOutcome> ExecuteAsync(
        PlaybackControlTarget target,
        string operationName,
        Func<PlaybackSession, Task<PlaybackControlOutcome>> apply,
        Func<PlaybackSession, PlaybackControlOutcome, Task> save,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = sessions.CaptureCurrent(target.GuildId);
        if (session is null)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Disconnected);
        }

        ControlReservation? reservation = null;
        var dispatched = false;
        try
        {
            if (target.VoiceGuildId != target.GuildId || target.VoiceChannelId is null or 0
                || target.VoiceChannelId != transport.GetVoiceChannelId(session.Player))
            {
                return new PlaybackControlOutcome(PlaybackControlStatus.WrongVoiceChannel);
            }

            if (!await sessionValidator.ValidateExistingAsync(session, cancellationToken).ConfigureAwait(false))
            {
                return new PlaybackControlOutcome(sessions.IsCurrent(session)
                    ? PlaybackControlStatus.Disconnected
                    : PlaybackControlStatus.Superseded);
            }

            cancellationToken.ThrowIfCancellationRequested();
            reservation = sessions.ReserveControl(session, operationName);
            var attempt = sessions.GetReadyAttemptId(session);
            var result = await sessions.RunTransportAsync(session, () =>
            {
                sessions.ValidateControl(session, reservation);
                if (target.VoiceChannelId != transport.GetVoiceChannelId(session.Player))
                {
                    return Task.FromResult(new PlaybackControlOutcome(PlaybackControlStatus.WrongVoiceChannel));
                }

                dispatched = true;
                return apply(session);
            }).ConfigureAwait(false);

            if (result.Status != PlaybackControlStatus.Applied)
            {
                return result;
            }

            var committed = await sessions.MutateAsync(session, async () =>
            {
                sessions.ValidateControl(session, reservation);
                // A database operation admitted earlier may have delayed this write past a track change.
                if (result.Track is { } track && (sessions.GetReadyAttemptId(session) != attempt
                    || transport.ReadTrack(session.Player)?.Identity != track.Identity))
                {
                    return new PlaybackControlOutcome(PlaybackControlStatus.Superseded);
                }

                try
                {
                    await save(session, result).ConfigureAwait(false);
                    return result;
                }
                catch (Exception exception) when (exception is not PlaybackSessionExpiredException)
                {
                    // The remote change already happened. Retrying it can repeat an acknowledged command.
                    return result with
                    {
                        Status = PlaybackControlStatus.PersistencePending,
                        Failure = exception
                    };
                }
            }).ConfigureAwait(false);

            sessions.ValidateControl(session, reservation);
            return committed;
        }
        catch (PlaybackSessionExpiredException)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Superseded);
        }
        catch (PlaybackOperationBusyException)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Busy);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new PlaybackControlOutcome(dispatched
                ? PlaybackControlStatus.OutcomeUnknown
                : PlaybackControlStatus.Failed, Failure: exception);
        }
        finally
        {
            if (reservation is not null)
            {
                sessions.ReleaseControl(reservation);
            }
        }
    }
}
