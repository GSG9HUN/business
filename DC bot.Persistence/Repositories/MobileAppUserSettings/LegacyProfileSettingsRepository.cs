using DC_bot.Interface.Service.Persistence.MobileAppUserSettings;
using DC_bot.Interface.Service.Persistence.Models.MobileAppUserSettings;
using MelodiasMario.Identity.Core.Profile;
using MelodiasMario.Identity.Core.Profile.Models;

namespace DC_bot.Repositories.MobileAppUserSettings;

/// <summary>
/// Preserves existing default creation and partial-update storage behavior.
/// </summary>
public sealed class LegacyProfileSettingsRepository : IProfileSettingsRepository
{
    private readonly IMobileAppUserSettingsRepository _mobileAppUserSettingsRepository;

    public LegacyProfileSettingsRepository(IMobileAppUserSettingsRepository mobileAppUserSettingsRepository)
    {
        _mobileAppUserSettingsRepository = mobileAppUserSettingsRepository;
    }

    public async Task<ProfileSettings> GetOrCreateAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var settings = await _mobileAppUserSettingsRepository.GetOrCreateAsync(discordUserId, cancellationToken);

        return Map(settings);
    }

    public async Task<ProfileSettings> PatchAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        var legacyPatch = new MobileAppUserSettingsPatchRecord(
            patch.LanguageCode,
            patch.Theme,
            patch.HapticFeedbackEnabled,
            patch.SoundEffectsEnabled,
            patch.TelemetryEnabled);

        var settings = await _mobileAppUserSettingsRepository.PatchAsync(discordUserId, legacyPatch, cancellationToken);

        return Map(settings);
    }

    private static ProfileSettings Map(MobileAppUserSettingsRecord settings)
    {
        return new ProfileSettings(
            settings.DiscordUserId,
            settings.LanguageCode,
            settings.Theme,
            settings.HapticFeedbackEnabled,
            settings.SoundEffectsEnabled,
            settings.TelemetryEnabled,
            settings.UpdatedAtUtc);
    }
}
