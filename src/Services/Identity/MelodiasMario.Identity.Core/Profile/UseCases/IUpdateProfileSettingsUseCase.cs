using MelodiasMario.Identity.Core.Profile.Models;

namespace MelodiasMario.Identity.Core.Profile.UseCases;

/// <summary>Runs the UpdateProfileSettings operation locally or through the Identity owner.</summary>
public interface IUpdateProfileSettingsUseCase
{
    Task<ProfileSettingsUpdateResult> ExecuteAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken);
}
