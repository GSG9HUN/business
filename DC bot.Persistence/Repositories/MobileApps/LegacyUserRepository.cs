using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Identity.Core.Users.Models;

namespace DC_bot.Repositories.MobileApps;

/// <summary>
/// Reads the existing user storage through the Identity-owned port.
/// </summary>
public sealed class LegacyUserRepository : IUserRepository
{
    private readonly IMobileAppUserRepository _mobileAppUserRepository;

    public LegacyUserRepository(IMobileAppUserRepository mobileAppUserRepository)
    {
        _mobileAppUserRepository = mobileAppUserRepository;
    }

    public async Task<UserProfile?> GetUserAsync(
        ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var user = await _mobileAppUserRepository.GetUserAsync(discordUserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        return new UserProfile(
            user.DiscordUserId,
            user.Username,
            user.GlobalName,
            user.AvatarHash,
            user.CreatedAtUtc,
            user.LastLoginAtUtc);
    }
}
