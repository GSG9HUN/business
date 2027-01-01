using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.Presentation;

internal static class GuildsPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Command(CommandNames.MusicStatus, LocalizationKeys.ResponseMusicStatusTitle);
        ResponseTitles.Command(CommandNames.MusicConfig, LocalizationKeys.ResponseMusicSettingsTitle);
        ResponseTitles.Outcome(LocalizationKeys.LanguageCommandError, LocalizationKeys.ResponseHtmlLanguageCommandErrorTitle);
        ResponseTitles.Outcome(LocalizationKeys.LanguageCommandInvalidLanguage, LocalizationKeys.ResponseOutcomeLanguageCommandInvalidLanguageTitle);
        ResponseTitles.Outcome(LocalizationKeys.MusicConfigForbidden, LocalizationKeys.ResponsePermissionTitle);
        ResponseTitles.Outcome(LocalizationKeys.TwentyFourSevenCommandEnabled, LocalizationKeys.ResponseAlwaysOnEnabledTitle);
        ResponseTitles.Outcome(LocalizationKeys.TwentyFourSevenCommandDisabled, LocalizationKeys.ResponseAlwaysOnDisabledTitle);
        ResponseTitles.Outcome(LocalizationKeys.LanguageCommandResponse, LocalizationKeys.ResponseLanguageTitle);
    }
}
