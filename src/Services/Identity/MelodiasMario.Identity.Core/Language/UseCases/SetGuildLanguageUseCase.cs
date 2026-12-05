namespace MelodiasMario.Identity.Core.Language.UseCases;

/// <summary>
/// Validates and persists a guild's selected language.
/// </summary>
public sealed class SetGuildLanguageUseCase
{
    private readonly IGuildLanguageRepository _guildLanguageRepository;

    public SetGuildLanguageUseCase(IGuildLanguageRepository guildLanguageRepository)
    {
        _guildLanguageRepository = guildLanguageRepository;
    }

    public bool Execute(ulong guildId, string language)
    {
        if (!LanguageCode.TryNormalize(language, out var normalized))
        {
            return false;
        }

        _guildLanguageRepository.SaveLanguage(guildId, normalized);

        return true;
    }
}
