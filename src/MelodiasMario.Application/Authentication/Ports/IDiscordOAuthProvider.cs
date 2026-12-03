using MelodiasMario.Application.Authentication.Models;

namespace MelodiasMario.Application.Authentication.Ports;

/// <summary>Resolves Discord authorization without exposing OAuth protocol payloads.</summary>
public interface IDiscordOAuthProvider
{
    /// <summary>Builds an authorization URL for the supplied state.</summary>
    string CreateAuthorizeUrl(string state);

    /// <summary>Resolves an authorization code into user identity and guild membership.</summary>
    Task<DiscordLoginIdentity> ResolveCodeAsync(string code, CancellationToken cancellationToken);
}
