namespace MelodiasMario.Identity.Api.Models;

/// <summary>Tokens returned after ticket exchange or session refresh.</summary>
internal sealed record SessionReply(string AccessToken, string RefreshToken, int ExpiresInSeconds, long ExpiresAtMillis);
