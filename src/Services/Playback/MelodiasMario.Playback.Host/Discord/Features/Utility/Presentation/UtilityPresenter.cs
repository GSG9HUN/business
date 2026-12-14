using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.Presentation;

internal static class UtilityPresenter
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Outcome(LocalizationKeys.PingCommandResponse, LocalizationKeys.ResponseOutcomePingCommandResponseTitle);
        ResponseTitles.Outcome(LocalizationKeys.HelpCommandUnknown, LocalizationKeys.ResponseUnknownCommandTitle);
    }
}
