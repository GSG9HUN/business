using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

/// <summary>Persists a guild-local snapshot or a composed mobile draft without committing the draft.</summary>
public sealed class SaveAudioEffectPresetUseCase(
    AudioEffectsWorkflow workflow,
    PlaybackSessionStore<PlaybackFilterState> sessions,
    IAudioEffectPresetRepository presets,
    IAudioEffectCodec codec)
{
    public Task<AudioEffectsResult> ExecuteAsync(ulong guildId, PresetAccess access, string presetName,
        bool overwrite, Func<PlaybackFilterState, PlaybackFilterState>? draft, CancellationToken cancellationToken)
    {
        if (!access.CanManage)
        {
            return Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.Forbidden));
        }

        if (!CustomPresets.TryNormalizePresetName(presetName, out var name))
        {
            return Task.FromResult(new AudioEffectsResult(AudioEffectsStatus.InvalidPreset));
        }

        var target = new PlaybackControlTarget(guildId, guildId, access.VoiceChannelId);
        return workflow.RunAsync(target, "save", true, async (session, reservation) =>
        {
            var current = await workflow.ReconcileAsync(session, reservation, cancellationToken);
            var snapshot = draft is null ? current : codec.Normalize(draft(current));
            if (!CustomPresets.IsValidCustomState(snapshot))
            {
                return new(AudioEffectsStatus.UnsupportedPreset);
            }

            var definition = codec.Serialize(snapshot);
            var saved = await sessions.MutateAsync(session, () =>
            {
                sessions.ValidateControl(session, reservation);
                return presets.SaveAsync(guildId, name, AudioEffectsStorageCodec.SchemaVersion,
                    definition, access.ActorId, overwrite, cancellationToken);
            });
            return new(saved ? AudioEffectsStatus.Saved : AudioEffectsStatus.Exists, Name: name);
        }, cancellationToken);
    }
}
