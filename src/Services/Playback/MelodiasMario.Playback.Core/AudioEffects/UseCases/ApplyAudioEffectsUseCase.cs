using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

/// <summary>Commits once and confirms only a matching remote observation.</summary>
public sealed class ApplyAudioEffectsUseCase(
    AudioEffectsWorkflow workflow,
    PlaybackSessionStore<PlaybackFilterState> sessions,
    IAudioEffectsTransport transport,
    IPlaybackControlTransport controls,
    IAudioEffectCodec codec)
{
    public Task<AudioEffectsResult> ExecuteAsync(PlaybackControlTarget target, string operation,
        Func<PlaybackFilterState, PlaybackFilterState> mutation, string? presetName, CancellationToken cancellationToken) =>
        workflow.RunAsync(target, operation, true, async (session, reservation) =>
        {
            var previous = await workflow.ReconcileAsync(session, reservation, cancellationToken);
            var desired = codec.Normalize(mutation(previous));
            var supported = await transport.GetSupportedFiltersAsync(session.Player, cancellationToken);
            sessions.ValidateControl(session, reservation);
            if (!desired.ConfiguredNames().All(supported.Contains))
            {
                return new(AudioEffectsStatus.Unsupported);
            }

            var occurrence = previous.Timescale != desired.Timescale ? sessions.GetReadyOccurrence(session) : null;
            var dispatched = false;
            var confirmed = false;
            var volume = controls.GetVolumePercent(session.Player);
            sessions.BeginFilterChange(session, desired);
            try
            {
                transport.Stage(session.Player, desired);
                var observed = await sessions.RunTransportAsync(session, async () =>
                {
                    sessions.ValidateControl(session, reservation);
                    cancellationToken.ThrowIfCancellationRequested();
                    dispatched = true;
                    await transport.CommitAsync(session.Player, cancellationToken);
                    sessions.ValidateControl(session, reservation);
                    return await transport.ReadAsync(session.Player, cancellationToken);
                });
                sessions.ValidateControl(session, reservation);
                if (!codec.Matches(desired, observed.State))
                {
                    return new(AudioEffectsStatus.Unknown, operation);
                }

                sessions.ConfirmFilters(session, observed.State);
                confirmed = true;
                await workflow.CheckpointAsync(session, reservation, observed, occurrence, cancellationToken);
                return new(AudioEffectsStatus.Applied, operation, observed.State, volume, presetName);
            }
            catch (Exception exception) when (dispatched && exception is not PlaybackSessionExpiredException
                && !(exception is OperationCanceledException && cancellationToken.IsCancellationRequested))
            {
                return confirmed
                    ? new(AudioEffectsStatus.Applied, operation, desired, volume, presetName, Failure: exception)
                    : new(AudioEffectsStatus.Unknown, operation, Failure: exception);
            }
            finally
            {
                if (!confirmed && sessions.IsCurrent(session))
                {
                    if (!dispatched)
                    {
                        sessions.ConfirmFilters(session, previous);
                    }

                    transport.Stage(session.Player, previous);
                }
            }
        }, cancellationToken);
}
