using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.AudioEffects.Presentation;

internal static class AudioEffectsPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Command(CommandNames.Volume, LocalizationKeys.ResponseVolumeTitle, LocalizationKeys.ResponseVolumeSuccessTitle, LocalizationKeys.ResponseVolumeInfoTitle);
        ResponseTitles.Command(CommandNames.Filters, LocalizationKeys.ResponseFiltersTitle, LocalizationKeys.ResponseFiltersSuccessTitle, LocalizationKeys.ResponseFiltersInfoTitle);
        ResponseTitles.Command(CommandNames.BassBoost, LocalizationKeys.ResponseFiltersTitle, LocalizationKeys.ResponseBassBoostSuccessTitle, LocalizationKeys.ResponseBassBoostInfoTitle);
        ResponseTitles.Command(CommandNames.Speed, LocalizationKeys.ResponseFiltersTitle, LocalizationKeys.ResponseSpeedSuccessTitle, LocalizationKeys.ResponseSpeedInfoTitle);
        ResponseTitles.Command(CommandNames.Pitch, LocalizationKeys.ResponseFiltersTitle, LocalizationKeys.ResponsePitchSuccessTitle, LocalizationKeys.ResponsePitchInfoTitle);
        ResponseTitles.Command(CommandNames.Karaoke, LocalizationKeys.ResponseFiltersTitle, LocalizationKeys.ResponseKaraokeSuccessTitle, LocalizationKeys.ResponseKaraokeInfoTitle);
        ResponseTitles.Outcome(LocalizationKeys.FiltersCommandInvalid, LocalizationKeys.ResponseOutcomeFiltersCommandInvalidTitle);
        ResponseTitles.Outcome(LocalizationKeys.FiltersCommandOperationFailed, LocalizationKeys.ResponseOutcomeFiltersCommandOperationFailedTitle);
        ResponseTitles.Outcome(LocalizationKeys.FilterPresetMissing, LocalizationKeys.ResponseOutcomeFilterPresetMissingTitle);
        ResponseTitles.Outcome(LocalizationKeys.VolumeCommandInvalid, LocalizationKeys.ResponseInvalidVolumeTitle);
        ResponseTitles.Outcome(LocalizationKeys.FiltersParameterInvalid, LocalizationKeys.ResponseInvalidEffectsTitle);
        ResponseTitles.Outcome(LocalizationKeys.FiltersAdvancedInvalid, LocalizationKeys.ResponseInvalidEffectsTitle);
        ResponseTitles.Outcome(LocalizationKeys.BassBoostCommandInvalid, LocalizationKeys.ResponseInvalidEffectsTitle);
        ResponseTitles.Outcome(LocalizationKeys.FilterPresetForbidden, LocalizationKeys.ResponsePermissionTitle);
    }
}
