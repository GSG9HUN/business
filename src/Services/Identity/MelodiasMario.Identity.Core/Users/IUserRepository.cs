using MelodiasMario.Identity.Core.Users.Models;

namespace MelodiasMario.Identity.Core.Users;

/// <summary>
/// Reads stored mobile user identity metadata.
/// </summary>
public interface IUserRepository
{
    Task<UserProfile?> GetUserAsync(ulong discordUserId, CancellationToken cancellationToken);
}
