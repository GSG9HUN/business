namespace MelodiasMario.Identity.Core.Language.UseCases;

/// <summary>
/// Validates and persists a guild's selected language.
/// </summary>
public sealed class SetGuildLanguageUseCase
{
    private readonly IGuildLanguageRepository _repository;

    public SetGuildLanguageUseCase(IGuildLanguageRepository repository)
    {
        _repository = repository;
    }

    public bool Execute(ulong guildId, string language)
    {
        if (!LanguageCode.TryNormalize(language, out var normalized))
        {
            return false;
        }

        _repository.SaveLanguage(guildId, normalized);

        return true;
    }
}
