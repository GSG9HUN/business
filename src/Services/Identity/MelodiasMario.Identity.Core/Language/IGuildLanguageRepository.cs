namespace MelodiasMario.Identity.Core.Language;

/// <summary>
/// Persists a guild language and makes it available to the active localization provider.
/// </summary>
public interface IGuildLanguageRepository
{
    /// <summary>Returns no value when the guild has no language preference.</summary>
    Task<string?> ReadAsync(ulong guildId, CancellationToken cancellationToken);

    /// <summary>Stores an already normalized preference.</summary>
    Task SaveAsync(ulong guildId, string language, CancellationToken cancellationToken);
}
