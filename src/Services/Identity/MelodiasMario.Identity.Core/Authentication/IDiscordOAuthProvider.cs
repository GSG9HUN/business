using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Exchanges Discord authorization codes and retrieves the authenticated identity.
/// </summary>
public interface IDiscordOAuthProvider
{
    string CreateAuthorizeUrl(string state);

    Task<DiscordLoginIdentity> GetIdentityAsync(string code, CancellationToken cancellationToken);
}
