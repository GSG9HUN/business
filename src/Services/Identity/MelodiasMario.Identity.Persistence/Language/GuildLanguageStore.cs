using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Language;

/// <summary>Stores Discord guild preferences independently of mobile profile settings.</summary>
public sealed class GuildLanguageStore : IGuildLanguageRepository
{
    private readonly IDbContextFactory<IdentityDbContext> _identityDbContextFactory;

    public GuildLanguageStore(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    {
        _identityDbContextFactory = identityDbContextFactory;
    }

    public async Task<string> ReadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var identityDbContext = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);

        return await identityDbContext.GuildLanguagePreferences
            .Where(preference => preference.GuildId == guildId)
            .Select(preference => preference.LanguageCode)
            .SingleOrDefaultAsync(cancellationToken) ?? LanguageCode.English;
    }

    public async Task SaveAsync(ulong guildId, string language, CancellationToken cancellationToken)
    {
        await using var identityDbContext = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        await identityDbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO guild_language_preferences (guild_id, language_code)
            VALUES ({(decimal)guildId}, {language})
            ON CONFLICT (guild_id) DO UPDATE SET language_code = excluded.language_code, updated_at_utc = now()
            WHERE guild_language_preferences.language_code IS DISTINCT FROM excluded.language_code
            """,
            cancellationToken);
    }
}
