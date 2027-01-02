using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Discovery.Persistence.Search;

/// <summary>Stores the search picker preference for each Discord user.</summary>
public sealed class SearchSettingsRepository(IDbContextFactory<DiscoveryDbContext> contextFactory) : ISearchSettingsRepository
{
    private const string PrimaryKey = "user_music_settings_pkey";

    /// <inheritdoc />
    public async Task<bool> GetPickerAsync(ulong userId, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.UserMusicSettings.AsNoTracking()
            .Where(settings => settings.UserId == (decimal)userId)
            .Select(settings => settings.SearchPickerEnabled)
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task SetPickerAsync(ulong userId, bool enabled, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var (preference, _) = await db.GetOrInsertAsync(
            row => row.UserId == (decimal)userId,
            new UserMusicSettingsEntity { UserId = userId, SearchPickerEnabled = enabled },
            PrimaryKey,
            cancellationToken
        );

        if (preference.SearchPickerEnabled == enabled)
        {
            return;
        }

        preference.SearchPickerEnabled = enabled;
        await db.SaveChangesAsync(cancellationToken);
    }
}
