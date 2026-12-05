using DC_bot.Interface.Service.Localization;
using MelodiasMario.Identity.Core.Language;

namespace DC_bot.Service.Localization;

/// <summary>
/// Retains the active JSON preference store and translation cache until ownership cutover.
/// </summary>
public sealed class LegacyGuildLanguageRepository : IGuildLanguageRepository
{
    private readonly ILocalizationService _localization;

    public LegacyGuildLanguageRepository(ILocalizationService localization)
    {
        _localization = localization;
    }

    public void SaveLanguage(ulong guildId, string language)
    {
        _localization.SaveLanguage(guildId, language);
    }
}
