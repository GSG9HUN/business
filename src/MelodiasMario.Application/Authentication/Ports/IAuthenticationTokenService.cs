namespace MelodiasMario.Application.Authentication.Ports;

/// <summary>Issues access and refresh tokens without exposing their technical representation.</summary>
public interface IAuthenticationTokenService
{
    /// <summary>Gets the access token lifetime in seconds.</summary>
    int AccessTokenLifetimeSeconds { get; }

    /// <summary>Issues an access token for a persisted mobile session.</summary>
    string CreateAccessToken(Guid sessionId, ulong discordUserId);

    /// <summary>Creates a cryptographically random refresh token.</summary>
    string CreateRefreshToken();

    /// <summary>Hashes a refresh token for persistence.</summary>
    string HashRefreshToken(string refreshToken);
}
