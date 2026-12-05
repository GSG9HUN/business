using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Persistence.Database;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Profile;

/// <summary>
/// Creates settings with database defaults and updates only explicitly supplied fields.
/// </summary>
public sealed class ProfileSettingsRepository : IProfileSettingsRepository
{
    private readonly IDbContextFactory<IdentityDbContext> _dbContextFactory;

    public ProfileSettingsRepository(IDbContextFactory<IdentityDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<ProfileSettings> GetOrCreateAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await EnsureExistsAsync(dbContext, discordUserId, cancellationToken);

        return await ReadSettingsAsync(dbContext, discordUserId, cancellationToken);
    }

    public async Task<ProfileSettings> PatchAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await EnsureExistsAsync(dbContext, discordUserId, cancellationToken);

        if (HasChanges(patch))
        {
            var now = DateTimeOffset.UtcNow;

            await dbContext.MobileAppUserSettings
                .Where(settings => settings.DiscordUserId == discordUserId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(settings => settings.LanguageCode, settings => patch.LanguageCode ?? settings.LanguageCode)
                    .SetProperty(settings => settings.Theme, settings => patch.Theme ?? settings.Theme)
                    .SetProperty(settings => settings.HapticFeedbackEnabled, settings => patch.HapticFeedbackEnabled ?? settings.HapticFeedbackEnabled)
                    .SetProperty(settings => settings.SoundEffectsEnabled, settings => patch.SoundEffectsEnabled ?? settings.SoundEffectsEnabled)
                    .SetProperty(settings => settings.TelemetryEnabled, settings => patch.TelemetryEnabled ?? settings.TelemetryEnabled)
                    .SetProperty(settings => settings.UpdatedAtUtc, now),
                    cancellationToken);
        }

        return await ReadSettingsAsync(dbContext, discordUserId, cancellationToken);
    }

    internal static async Task EnsureExistsAsync(
        IdentityDbContext dbContext,
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO mobile_app_user_settings (discord_user_id)
            VALUES ({(decimal)discordUserId})
            ON CONFLICT (discord_user_id) DO NOTHING
            """,
            cancellationToken);
    }

    private static bool HasChanges(ProfileSettingsPatch patch)
    {
        return patch.LanguageCode is not null
            || patch.Theme is not null
            || patch.HapticFeedbackEnabled is not null
            || patch.SoundEffectsEnabled is not null
            || patch.TelemetryEnabled is not null;
    }

    private static Task<ProfileSettings> ReadSettingsAsync(
        IdentityDbContext dbContext,
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        return dbContext.MobileAppUserSettings
            .AsNoTracking()
            .Where(settings => settings.DiscordUserId == discordUserId)
            .Select(settings => new ProfileSettings(
                settings.DiscordUserId,
                settings.LanguageCode,
                settings.Theme,
                settings.HapticFeedbackEnabled,
                settings.SoundEffectsEnabled,
                settings.TelemetryEnabled,
                settings.UpdatedAtUtc))
            .FirstAsync(cancellationToken);
    }
}
