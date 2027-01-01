using System.Globalization;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation.Models;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

/// <summary>Localizes filter results and renders lazy custom preset pages for Discord.</summary>
public sealed class PlaybackFilterPresenter(
    ILocalizationService localizationService,
    IAudioEffectPresetRepository presetRepository,
    ILogger<PlaybackFilterPresenter> logger)
{
    public async Task<PlaybackControlResult> PresentAsync(
        ulong guildId, Task<AudioEffectsResult> pending, CancellationToken token)
    {
        var response = await pending;
        if (response.Failure is { } failure)
        {
            logger.LogWarning(failure, "Filter operation {Operation} returned {Status} for guild {GuildId}",
                response.Operation, response.Status, guildId);
        }

        return response.Status switch
        {
            AudioEffectsStatus.Current => Current(guildId, response),
            AudioEffectsStatus.Applied => Applied(guildId, response),
            AudioEffectsStatus.Help => PlaybackControlResult.Information(
                localizationService.Get(guildId, LocalizationKeys.FiltersAdvancedHelp)),
            AudioEffectsStatus.BuiltIns => PlaybackControlResult.Information(
                localizationService.Get(guildId, LocalizationKeys.FiltersCommandPresets, string.Join(", ", response.Names!))),
            AudioEffectsStatus.CustomList => await ListAsync(guildId, response.Page, token),
            AudioEffectsStatus.Saved => PlaybackControlResult.Succeeded(
                localizationService.Get(guildId, LocalizationKeys.FilterPresetSaved, response.Name!)),
            AudioEffectsStatus.Deleted => PlaybackControlResult.Succeeded(
                localizationService.Get(guildId, LocalizationKeys.FilterPresetDeleted, response.Name!)),
            AudioEffectsStatus.Disconnected => Reject(guildId, ValidationErrorKeys.BotIsNotConnectedError),
            AudioEffectsStatus.Busy => Reject(guildId, ValidationErrorKeys.PlaybackBusy),
            AudioEffectsStatus.Superseded => Reject(guildId, ValidationErrorKeys.PlaybackSuperseded),
            AudioEffectsStatus.WrongVoice => Reject(guildId, LocalizationKeys.PlaybackWrongVoiceChannel),
            AudioEffectsStatus.InvalidCommand => Reject(guildId, LocalizationKeys.FiltersCommandInvalid),
            AudioEffectsStatus.InvalidParameter => Reject(guildId, LocalizationKeys.FiltersParameterInvalid),
            AudioEffectsStatus.InvalidBass => Reject(guildId, LocalizationKeys.BassBoostCommandInvalid),
            AudioEffectsStatus.InvalidAdvanced => Reject(guildId, LocalizationKeys.FiltersAdvancedInvalid),
            AudioEffectsStatus.InvalidPreset => Reject(guildId, LocalizationKeys.FilterPresetInvalid),
            AudioEffectsStatus.MissingPreset => Reject(guildId, LocalizationKeys.FilterPresetMissing),
            AudioEffectsStatus.UnsupportedPreset => Reject(guildId, LocalizationKeys.FilterPresetUnsupported),
            AudioEffectsStatus.Forbidden => Reject(guildId, LocalizationKeys.FilterPresetForbidden),
            AudioEffectsStatus.Exists => Reject(guildId, LocalizationKeys.FilterPresetExists),
            AudioEffectsStatus.Unsupported => Reject(guildId, LocalizationKeys.FiltersCommandUnsupported),
            AudioEffectsStatus.Unknown => Reject(guildId, LocalizationKeys.FiltersCommandOutcomeUnknown),
            _ => Reject(guildId, LocalizationKeys.FiltersCommandOperationFailed)
        };
    }

    private async Task<PlaybackControlResult> ListAsync(ulong guildId, int page, CancellationToken token)
    {
        var request = new PaginationRequest(async (number, cancellation) =>
        {
            var total = await presetRepository.CountAsync(guildId, cancellation);
            var pages = Math.Max(1, (int)Math.Ceiling(total / 10d));
            var selected = Math.Clamp(number, 1, pages);
            var presets = await presetRepository.ListAsync(guildId, selected, cancellation);
            return new PaginationPage(localizationService.Get(guildId, LocalizationKeys.PaginationPresetsTitle),
                string.Join("\n", presets.Select(preset => preset.Name)), selected, pages, total);
        }, page);
        var initial = await request.LoadPageAsync(page, token);
        return PlaybackControlResult.Succeeded(localizationService.Get(guildId, LocalizationKeys.FilterPresetList,
            initial.Number, initial.Description)) with
        {
            Pagination = request with
            {
                InitialContent = initial
            }
        };
    }

    private PlaybackControlResult Current(ulong guildId, AudioEffectsResult response)
    {
        var previous = response.State!;
        var result = response.Operation switch
        {
            "speed" => localizationService.Get(guildId, LocalizationKeys.SpeedCommandCurrent,
                Number(previous.Timescale?.Speed ?? 1f)),
            "karaoke" => localizationService.Get(guildId, LocalizationKeys.KaraokeDesignState,
                localizationService.Get(guildId, previous.Karaoke is null ? "music_disabled" : "music_enabled")),
            "pitch" => localizationService.Get(guildId, LocalizationKeys.PitchCommandCurrent,
                Number(previous.Timescale?.Pitch ?? 1f)),
            _ => FormatState(guildId, previous, response.OutputPercent)
        };
        return PlaybackControlResult.Information(result);
    }

    private PlaybackControlResult Applied(ulong guildId, AudioEffectsResult response)
    {
        var operation = response.Operation;
        var presetName = response.Name;
        var desired = response.State!;
        var warning = operation == "preset" && presetName == "bass-heavy"
            ? localizationService.Get(guildId, LocalizationKeys.FiltersCommandHeavyWarning)
            : string.Empty;

        if (response.Failure is not null)
        {
            warning += "\n" + localizationService.Get(guildId, LocalizationKeys.PlaybackControlPending);
        }

        var summary = FormatState(guildId, desired, response.OutputPercent);
        var text = operation switch
        {
            "reset" => localizationService.Get(guildId, LocalizationKeys.FiltersCommandReset,
                Number(response.OutputPercent)) + warning,
            "preset" or "custom-preset" => localizationService.Get(guildId, LocalizationKeys.FiltersCommandPresetApplied,
                presetName!, summary, warning),
            _ => localizationService.Get(guildId, LocalizationKeys.FiltersCommandApplied, summary, warning)
        };
        var outcome = warning.Length > 0 ? PlaybackControlResult.Warning(text) : PlaybackControlResult.Succeeded(text);
        var titleKey = operation == "reset" ? LocalizationKeys.FilterDesignResetTitle
            : operation is "preset" or "custom-preset" ? LocalizationKeys.FilterDesignPresetTitle
            : operation == "karaoke" ? desired.Karaoke is null
                ? LocalizationKeys.KaraokeDesignOffTitle : LocalizationKeys.KaraokeDesignOnTitle
            : null;
        return outcome with
        {
            ResponseTitleKey = titleKey
        };
    }

    /// <summary>Formats confirmed numeric values without exposing SDK type names or private protocol state.</summary>
    private string FormatState(ulong guildId, PlaybackFilterState snapshot, float outputPercent)
    {
        var filters = snapshot;
        var none = localizationService.Get(guildId, LocalizationKeys.PlaybackDetailsNone);
        var names = filters.ConfiguredNames().Concat(filters.AdditionalFilters?.Keys ?? [])
            .ToArray();
        var equalizer = filters.Equalizer is { } bands
            ? string.Join(", ", bands.OrderBy(band => band.Band)
                .Select(band => $"{band.Band}: {EqualizerGainConverter.ToDecibels(band.Gain):+0.#;-0.#;0} dB"))
            : none;
        var description = localizationService.Get(guildId, LocalizationKeys.FiltersCommandState,
            Number(outputPercent), Number(filters.Timescale?.Speed ?? 1f),
            Number(filters.Timescale?.Pitch ?? 1f), Number(filters.Timescale?.Rate ?? 1f),
            Number((filters.Volume ?? 1f) * 100f), equalizer, names.Length == 0 ? none : string.Join(", ", names));

        if (filters.Karaoke is { } karaoke)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsKaraoke,
                Number(karaoke.Level ?? 1f), Number(karaoke.MonoLevel ?? 1f),
                Number(karaoke.FilterBand ?? 220f), Number(karaoke.FilterWidth ?? 100f));
        }
        if (filters.Rotation is { } rotation)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsRotation, Number(rotation.Frequency ?? 0f));
        }
        if (filters.LowPass is { } lowPass)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsLowPass, Number(lowPass.SmoothingFactor ?? 0f));
        }
        if (filters.ChannelMix is { } mix)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsChannelMix,
                Number(mix.LeftToLeft ?? 1f), Number(mix.LeftToRight ?? 0f),
                Number(mix.RightToLeft ?? 0f), Number(mix.RightToRight ?? 1f));
        }
        if (filters.Tremolo is { } tremolo)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsTremolo,
                Number(tremolo.Frequency ?? 2f), Number(tremolo.Depth ?? 0.5f));
        }
        if (filters.Vibrato is { } vibrato)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsVibrato,
                Number(vibrato.Frequency ?? 2f), Number(vibrato.Depth ?? 0.5f));
        }
        if (filters.Distortion is { } distortion)
        {
            description += localizationService.Get(guildId, LocalizationKeys.FiltersDetailsDistortion,
                Number(distortion.SinOffset ?? 0f), Number(distortion.SinScale ?? 1f),
                Number(distortion.CosOffset ?? 0f), Number(distortion.CosScale ?? 1f),
                Number(distortion.TanOffset ?? 0f), Number(distortion.TanScale ?? 1f),
                Number(distortion.Offset ?? 0f), Number(distortion.Scale ?? 1f));
        }

        return description;
    }

    /// <summary>Formats protocol numbers with invariant decimal separators.</summary>
    private static string Number(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>Returns a localized validation or uncertainty result through the existing playback contract.</summary>
    private PlaybackControlResult Reject(ulong guildId, string key)
    {
        return PlaybackControlResult.Failed(localizationService.Get(guildId, key), key);
    }
}
