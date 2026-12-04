using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Stores the profile, default preferences and visible guilds during login.
/// </summary>
public interface ILoginUserRepository
{
    Task SynchronizeAsync(DiscordLoginIdentity identity, CancellationToken cancellationToken);
}
