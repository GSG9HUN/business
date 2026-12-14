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

    public async Task<string?> ExecuteAsync(ulong guildId, string language, CancellationToken cancellationToken)
    {
        if (!LanguageCode.TryNormalize(language, out var normalized))
        {
            return null;
        }

        await _guildLanguageRepository.SaveAsync(guildId, normalized, cancellationToken);

        return normalized;
    }
}
