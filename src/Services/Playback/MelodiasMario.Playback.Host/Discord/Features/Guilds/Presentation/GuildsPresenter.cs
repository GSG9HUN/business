using DC_bot.Constants;

namespace DC_bot.Service.Presentation;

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
