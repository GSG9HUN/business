using MelodiasMario.Application.Users.Models;
using MelodiasMario.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Interface.Service.Persistence.MobileAppUserSettings;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;
using MelodiasMario.Interface.Service.Persistence.Models.MobileAppUserSettings;

namespace MelodiasMario.Application.Users;

/// <summary>Owns profile lookup, default settings creation and validated partial settings updates.</summary>
public sealed class ProfileService(
    IMobileAppUserRepository userRepository,
    IMobileAppUserSettingsRepository settingsRepository
)
{
    /// <summary>Reads stored identity without loading or creating settings.</summary>
    public Task<MobileAppUserRecord?> GetUserAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        return userRepository.GetUserAsync(discordUserId, cancellationToken);
    }

    /// <summary>Loads default settings only when the stored user exists.</summary>
    public async Task<ProfileSnapshot?> GetProfileAsync(ulong discordUserId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var settings = await settingsRepository.GetOrCreateAsync(discordUserId, cancellationToken);
        return new ProfileSnapshot(user, settings);
    }

    /// <summary>Normalizes provided values in their existing validation order and persists a partial patch.</summary>
    public async Task<(ProfileSettingsError Error, MobileAppUserSettingsRecord? Settings)> UpdateSettingsAsync(
        ulong discordUserId,
        MobileAppUserSettingsPatchRecord patch,
        CancellationToken cancellationToken
    )
    {
        var requestedTheme = MobileAppTheme.Normalize(patch.Theme);

        if (patch.Theme is not null
            && (requestedTheme is null
            || !MobileAppTheme.IsValid(requestedTheme)))
        {
            return (ProfileSettingsError.InvalidTheme, null);
        }

        string? requestedLanguageCode = null;

        if (patch.LanguageCode is not null
            && !MobileAppLanguageCode.TryNormalize(patch.LanguageCode, out requestedLanguageCode))
        {
            return (ProfileSettingsError.InvalidLanguage, null);
        }

        var normalizedPatch = new MobileAppUserSettingsPatchRecord(
            requestedLanguageCode,
            requestedTheme,
            patch.HapticFeedbackEnabled,
            patch.SoundEffectsEnabled,
            patch.TelemetryEnabled
        );
        var saved = await settingsRepository.PatchAsync(discordUserId, normalizedPatch, cancellationToken);
        return (ProfileSettingsError.None, saved);
    }
}
