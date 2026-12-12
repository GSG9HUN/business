using System.Globalization;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Core.AudioEffects.UseCases;

/// <summary>Routes a text command or one validated, ordered mobile batch.</summary>
public sealed class FiltersUseCase(
    GetAudioEffectsUseCase getAudioEffects,
    ApplyAudioEffectsUseCase applyAudioEffects,
    SetKaraokeUseCase setKaraoke,
    SaveAudioEffectPresetUseCase savePreset,
    IAudioEffectPresetRepository presetRepository,
    IAudioEffectCodec codec)
{
    public async Task<AudioEffectsResult> ExecuteAsync(PlaybackControlTarget target, string[] commands, bool mobile,
        Func<CancellationToken, Task<PresetAccess>> resolveAccess, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (commands.Length == 0 || (!mobile && commands.Length != 1))
        {
            return new(AudioEffectsStatus.InvalidParameter);
        }

        var parts = commands[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var operation = parts.Length == 0 ? "show" : parts[0].ToLowerInvariant();
        if (mobile && (commands.Length > 1 || operation is not ("show" or "reset" or "preset" or "custom")))
        {
            var saving = commands.Length > 1 && commands[^1].StartsWith("custom save ", StringComparison.Ordinal);
            if (!AudioEffectParser.TryCreateMobileMutation(saving ? commands[..^1] : commands, out var mutation))
            {
                return new(AudioEffectsStatus.InvalidParameter);
            }

            if (saving)
            {
                var arguments = commands[^1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return await CustomAsync(target, arguments[1..], resolveAccess, cancellationToken, mutation);
            }

            return await applyAudioEffects.ExecuteAsync(target, "mobile", mutation!, null, cancellationToken);
        }

        if (operation == "custom")
        {
            return await CustomAsync(target, parts[1..], resolveAccess, cancellationToken);
        }

        if (operation == "advanced")
        {
            if (parts.Length == 1 || (parts.Length == 2 && parts[1].Equals("help", StringComparison.OrdinalIgnoreCase)))
            {
                return new(AudioEffectsStatus.Help);
            }

            if (parts[1].Equals("karaoke", StringComparison.OrdinalIgnoreCase))
            {
                return await setKaraoke.ExecuteAsync(target, parts[2..], cancellationToken);
            }

            if (!AudioEffectParser.TryCreateAdvancedMutation(parts[1..], out var mutation))
            {
                return new(AudioEffectsStatus.InvalidAdvanced);
            }

            return mutation is null
                ? await getAudioEffects.ExecuteAsync(target, operation, cancellationToken)
                : await applyAudioEffects.ExecuteAsync(target, operation, mutation, null, cancellationToken);
        }

        if (parts.Length <= 1 && operation is "show" or "list")
        {
            return await getAudioEffects.ExecuteAsync(target, operation, cancellationToken);
        }

        if (parts.Length == 1 && operation == "reset")
        {
            return await applyAudioEffects.ExecuteAsync(target, operation, _ => new(), null, cancellationToken);
        }

        if (parts.Length == 2 && operation == "preset")
        {
            var name = parts[1].ToLowerInvariant();
            if (BuiltInPresets.CreatePreset(name) is { } preset)
            {
                return await applyAudioEffects.ExecuteAsync(target, operation, _ => preset, name, cancellationToken);
            }
        }

        return new(AudioEffectsStatus.InvalidCommand);
    }

    private async Task<AudioEffectsResult> CustomAsync(PlaybackControlTarget target, string[] arguments,
        Func<CancellationToken, Task<PresetAccess>> resolveAccess, CancellationToken token,
        Func<PlaybackFilterState, PlaybackFilterState>? draft = null)
    {
        var guildId = target.GuildId;
        var operation = arguments.Length == 0 ? "list" : arguments[0].ToLowerInvariant();

        if (operation == "list")
        {
            var page = 1;

            if (arguments.Length > 2
                || (arguments.Length == 2
                    && (!int.TryParse(arguments[1], NumberStyles.None, CultureInfo.InvariantCulture, out page)
                        || page is < 1 or > 1000000)))
            {
                return new(AudioEffectsStatus.InvalidPreset);
            }

            return new(AudioEffectsStatus.CustomList, Page: page);
        }

        if (arguments.Length is < 2 or > 3
            || !CustomPresets.TryNormalizePresetName(arguments[1], out var name)
            || operation is not ("save" or "apply" or "delete")
            || (arguments.Length == 3
                && (operation != "save"
                    || !arguments[2].Equals("overwrite", StringComparison.OrdinalIgnoreCase))))
        {
            return new(AudioEffectsStatus.InvalidPreset);
        }

        if (operation == "apply")
        {
            var preset = await presetRepository.GetAsync(guildId, name, token);

            if (preset is null)
            {
                return new(AudioEffectsStatus.MissingPreset);
            }

            if (!CustomPresets.TryReadCustomPreset(codec, preset.SchemaVersion, preset.DefinitionJson, out var snapshot))
            {
                return new(AudioEffectsStatus.UnsupportedPreset);
            }

            return await applyAudioEffects.ExecuteAsync(target, "custom-preset", _ => snapshot!, name, token);
        }

        var access = await resolveAccess(token);
        if (!access.CanManage)
        {
            return new(AudioEffectsStatus.Forbidden);
        }

        if (operation == "delete")
        {
            return await presetRepository.DeleteAsync(guildId, name, token)
                ? new(AudioEffectsStatus.Deleted, Name: name)
                : new(AudioEffectsStatus.MissingPreset);
        }

        return await savePreset.ExecuteAsync(guildId, access, name, arguments.Length == 3, draft, token);
    }
}
