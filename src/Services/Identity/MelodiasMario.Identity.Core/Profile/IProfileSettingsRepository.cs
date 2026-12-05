using MelodiasMario.Identity.Core.Profile.Models;

namespace MelodiasMario.Identity.Core.Profile;

/// <summary>
/// Reads or creates defaults and updates only the supplied settings fields.
/// </summary>
public interface IProfileSettingsRepository
{
    Task<ProfileSettings> GetOrCreateAsync(
        ulong discordUserId,
        CancellationToken cancellationToken);

    Task<ProfileSettings> PatchAsync(
        ulong discordUserId,
        ProfileSettingsPatch patch,
        CancellationToken cancellationToken);
}
