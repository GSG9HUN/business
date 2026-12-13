using DC_bot.Constants;

namespace DC_bot.Service.Presentation;

internal static class UtilityPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Outcome(LocalizationKeys.PingCommandResponse, LocalizationKeys.ResponseOutcomePingCommandResponseTitle);
        ResponseTitles.Outcome(LocalizationKeys.HelpCommandUnknown, LocalizationKeys.ResponseUnknownCommandTitle);
    }
}
