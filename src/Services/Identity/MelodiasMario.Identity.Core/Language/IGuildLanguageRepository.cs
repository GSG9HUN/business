namespace MelodiasMario.Identity.Core.Language;

/// <summary>
/// Persists a guild language and makes it available to the active localization provider.
/// </summary>
public interface IGuildLanguageRepository
{
    Task SaveAsync(ulong guildId, string language, CancellationToken cancellationToken);
}
