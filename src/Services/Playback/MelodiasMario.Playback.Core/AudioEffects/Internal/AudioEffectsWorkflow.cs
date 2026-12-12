using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

/// <summary>Serializes the complete read, optional write and checkpoint under one guild reservation.</summary>
public sealed class AudioEffectsWorkflow(
    PlaybackSessionStore<PlaybackFilterState> sessions,
    IAudioEffectsTransport transport,
    IPlaybackControlTransport controls,
    IPlaybackControlPersistence persistence,
    IAudioEffectCodec codec)
{
    internal async Task<AudioEffectsResult> RunAsync(
        PlaybackControlTarget target, string operation, bool requireVoice,
        Func<PlaybackSession, ControlReservation, Task<AudioEffectsResult>> action,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = sessions.CaptureCurrent(target.GuildId);
        if (session is null)
        {
            return new(AudioEffectsStatus.Disconnected);
        }

        ControlReservation? reservation = null;
        try
        {
            if (requireVoice && (target.VoiceGuildId != target.GuildId
                || target.VoiceChannelId is null or 0
                || target.VoiceChannelId != controls.GetVoiceChannelId(session.Player)))
            {
                return new(AudioEffectsStatus.WrongVoice);
            }

            reservation = sessions.ReserveControl(session, "Filters." + operation);
            var valid = await transport.ValidateAsync(session.Player, cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (!valid)
            {
                return new(AudioEffectsStatus.Disconnected);
            }

            return await action(session, reservation);
        }
        catch (PlaybackOperationBusyException)
        {
            return new(AudioEffectsStatus.Busy);
        }
        catch (PlaybackSessionExpiredException)
        {
            return new(AudioEffectsStatus.Superseded);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new(AudioEffectsStatus.Failed, operation, Failure: exception);
        }
        finally
        {
            if (reservation is not null)
            {
                sessions.ReleaseControl(reservation);
            }
        }
    }

    /// <summary>Only a fresh independent read may reconcile a previously uncertain dispatch.</summary>
    internal async Task<PlaybackFilterState> ReconcileAsync(
        PlaybackSession session, ControlReservation reservation, CancellationToken cancellationToken)
    {
        var occurrence = sessions.GetReadyOccurrence(session);
        var previous = sessions.GetConfirmedFilters(session.GuildId);
        var pending = sessions.HasPendingFilterChange(session);
        var observed = await transport.ReadAsync(session.Player, cancellationToken);
        sessions.ValidateControl(session, reservation);
        transport.Stage(session.Player, observed.State);
        sessions.ConfirmFilters(session, observed.State);
        await CheckpointAsync(session, reservation, observed,
            pending && previous?.Timescale != observed.State.Timescale ? occurrence : null, cancellationToken);
        return observed.State;
    }

    internal Task<bool> CheckpointAsync(PlaybackSession session, ControlReservation reservation,
        AudioEffectsObservation observed, PlaybackOccurrence? occurrence, CancellationToken cancellationToken) =>
        sessions.MutateAsync(session, async () =>
        {
            sessions.ValidateControl(session, reservation);
            await persistence.SaveAudioEffectsAsync(session.GuildId, codec.Serialize(observed.State), cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (occurrence is not null && observed.Position is { } position
                && occurrence == sessions.GetReadyOccurrence(session))
            {
                await persistence.SaveSeekAsync(session.GuildId, position, observed.Paused, cancellationToken);
            }

            return true;
        });
}
