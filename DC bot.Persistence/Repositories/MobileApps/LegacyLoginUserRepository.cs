using DC_bot.Repositories.MobileAppUserSettings;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;

namespace DC_bot.Repositories.MobileApps;

/// <summary>Preserves the user, default settings and guild synchronization order for local login.</summary>
public sealed class LegacyLoginUserRepository(
    MobileAppUserRepository mobileAppUserRepository,
    MobileAppUserSettingsRepository mobileAppUserSettingsRepository) : ILoginUserRepository
{
    public async Task SynchronizeAsync(DiscordLoginIdentity identity, CancellationToken cancellationToken)
    {
        var userId = identity.User.DiscordUserId;
        await mobileAppUserRepository.UpsertUserAsync(identity.User, cancellationToken);
        await mobileAppUserSettingsRepository.EnsureExistsAsync(userId, cancellationToken);
        await mobileAppUserRepository.SyncUserGuildsAsync(userId, identity.Guilds, cancellationToken);
    }
}
