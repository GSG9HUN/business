using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

/// <summary>Lists node-supported presets or reconciles the current player without dispatching changes.</summary>
public sealed class GetAudioEffectsUseCase(
    AudioEffectsWorkflow workflow,
    PlaybackSessionStore<PlaybackFilterState> sessions,
    IPlaybackControlTransport controls,
    IAudioEffectsTransport transport)
{
    public Task<AudioEffectsResult> ExecuteAsync(
        PlaybackControlTarget target, string operation, CancellationToken cancellationToken) =>
        workflow.RunAsync(target, operation, false, async (session, reservation) =>
        {
            if (operation == "list")
            {
                var supported = await transport.GetSupportedFiltersAsync(session.Player, cancellationToken);
                sessions.ValidateControl(session, reservation);
                var names = BuiltInPresets.Names.Where(name =>
                    BuiltInPresets.CreatePreset(name)!.ConfiguredNames().All(supported.Contains)).ToArray();
                return new(AudioEffectsStatus.BuiltIns, Names: names);
            }

            var state = await workflow.ReconcileAsync(session, reservation, cancellationToken);
            return new(AudioEffectsStatus.Current, operation, state, controls.GetVolumePercent(session.Player));
        }, cancellationToken);
}
