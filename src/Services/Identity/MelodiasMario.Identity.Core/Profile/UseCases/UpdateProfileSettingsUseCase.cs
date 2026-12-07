using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Profile.Models;

namespace MelodiasMario.Identity.Core.Profile.UseCases;

/// <summary>
/// Validates supplied preferences before applying a partial update.
/// </summary>
public sealed class UpdateProfileSettingsUseCase : IUpdateProfileSettingsUseCase
{
    private readonly IProfileSettingsRepository _profileSettingsRepository;

    public UpdateProfileSettingsUseCase(IProfileSettingsRepository profileSettingsRepository)
    {
        _profileSettingsRepository = profileSettingsRepository;
    }

    public async Task<ProfileSettingsUpdateResult> ExecuteAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken)
    {
        var theme = ProfileTheme.Normalize(patch.Theme);

        if (patch.Theme is not null && (theme is null || !ProfileTheme.IsValid(theme)))
        {
            return new ProfileSettingsUpdateResult(ProfileSettingsUpdateStatus.InvalidTheme, null);
        }

        string? languageCode = null;

        if (patch.LanguageCode is not null
            && !LanguageCode.TryNormalize(patch.LanguageCode, out languageCode))
        {
            return new ProfileSettingsUpdateResult(ProfileSettingsUpdateStatus.InvalidLanguage, null);
        }

        var normalizedPatch = patch with
        {
            LanguageCode = languageCode,
            Theme = theme
        };

        var settings = await _profileSettingsRepository.PatchAsync(
            discordUserId,
            normalizedPatch,
            cancellationToken);

        return new ProfileSettingsUpdateResult(ProfileSettingsUpdateStatus.Success, settings);
    }
}
