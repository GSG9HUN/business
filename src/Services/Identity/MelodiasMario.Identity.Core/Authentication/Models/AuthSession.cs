namespace MelodiasMario.Identity.Core.Authentication.Models;

/// <summary>
/// Tokens issued after a successful ticket exchange or refresh.
/// </summary>
public sealed record AuthSession(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    long ExpiresAtMillis)
{
    public const int AccessTokenLifetimeSeconds = 900;
    public const int RefreshTokenLifetimeDays = 30;
}
