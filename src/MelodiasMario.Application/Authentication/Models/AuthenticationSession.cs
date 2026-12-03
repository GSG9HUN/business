namespace MelodiasMario.Application.Authentication.Models;

/// <summary>Carries issued mobile session tokens and the client expiry metadata.</summary>
public sealed record AuthenticationSession(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    long ExpiresAtMillis
);
