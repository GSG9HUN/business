using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Language;

/// <summary>Stores Discord guild preferences independently of mobile profile settings.</summary>
public sealed class GuildLanguageStore : IGuildLanguageRepository
{
    private const string PrimaryKey = "guild_language_preferences_pkey";
    private readonly IDbContextFactory<IdentityDbContext> _identityDbContextFactory;

    public GuildLanguageStore(IDbContextFactory<IdentityDbContext> identityDbContextFactory)
    {
        _identityDbContextFactory = identityDbContextFactory;
    }

    /// <inheritdoc />
    public async Task<string?> ReadAsync(ulong guildId, CancellationToken cancellationToken)
    {
        await using var identityDbContext = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);

        return await identityDbContext.GuildLanguagePreferences.Where(preference => preference.GuildId == guildId)
            .Select(preference => preference.LanguageCode)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SaveAsync(ulong guildId, string language, CancellationToken cancellationToken)
    {
        await using var db = await _identityDbContextFactory.CreateDbContextAsync(cancellationToken);
        var (preference, _) = await db.GetOrInsertAsync(
            row => row.GuildId == guildId,
            new GuildLanguagePreferenceEntity { GuildId = guildId, LanguageCode = language },
            PrimaryKey,
            cancellationToken
        );

        if (preference.LanguageCode == language)
        {
            return;
        }

        preference.LanguageCode = language;
        preference.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }
}
