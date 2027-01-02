using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;
using MelodiasMario.Identity.Persistence.Database;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Identity.Persistence.Profile;

/// <summary>
/// Creates settings with database defaults and updates only explicitly supplied fields.
/// </summary>
public sealed class ProfileSettingsRepository : IProfileSettingsRepository
{
    private const string PrimaryKey = "mobile_app_user_settings_pkey";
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

    /// <inheritdoc />
    public async Task<ProfileSettings> PatchAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        await EnsureExistsAsync(dbContext, discordUserId, cancellationToken);

        if (HasChanges(patch))
        {
            ApplyPatch(dbContext, discordUserId, patch);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return await ReadSettingsAsync(dbContext, discordUserId, cancellationToken);
    }

    /// <summary>Lets PostgreSQL initialize the defaults without overwriting an existing profile.</summary>
    internal static async Task EnsureExistsAsync(IdentityDbContext dbContext, ulong discordUserId, CancellationToken cancellationToken)
    {
        if (await dbContext.MobileAppUserSettings.AnyAsync(row => row.DiscordUserId == discordUserId, cancellationToken))
        {
            return;
        }

        var settings = new MobileAppUserSettingsEntity { DiscordUserId = discordUserId };
        await dbContext.TryInsertAsync(settings, PrimaryKey, cancellationToken);
    }

    /// <summary>Writes only supplied fields, including explicit default values, without loading a stale snapshot.</summary>
    private static void ApplyPatch(IdentityDbContext dbContext, ulong discordUserId, ProfileSettingsPatch patch)
    {
        var settings = new MobileAppUserSettingsEntity { DiscordUserId = discordUserId };
        var entry = dbContext.Attach(settings);

        settings.LanguageCode = patch.LanguageCode ?? settings.LanguageCode;
        settings.Theme = patch.Theme ?? settings.Theme;
        settings.HapticFeedbackEnabled = patch.HapticFeedbackEnabled ?? settings.HapticFeedbackEnabled;
        settings.SoundEffectsEnabled = patch.SoundEffectsEnabled ?? settings.SoundEffectsEnabled;
        settings.TelemetryEnabled = patch.TelemetryEnabled ?? settings.TelemetryEnabled;
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;

        entry.Property(row => row.LanguageCode).IsModified = patch.LanguageCode is not null;
        entry.Property(row => row.Theme).IsModified = patch.Theme is not null;
        entry.Property(row => row.HapticFeedbackEnabled).IsModified = patch.HapticFeedbackEnabled.HasValue;
        entry.Property(row => row.SoundEffectsEnabled).IsModified = patch.SoundEffectsEnabled.HasValue;
        entry.Property(row => row.TelemetryEnabled).IsModified = patch.TelemetryEnabled.HasValue;
    }

    /// <summary>Empty patches leave the update timestamp unchanged.</summary>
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
