namespace MelodiasMario.Identity.Core.Authentication.Models;

/// <summary>
/// A persisted refresh session. The plaintext refresh token is never stored.
/// </summary>
public sealed record StoredAuthSession(
    Guid SessionId,
    ulong DiscordUserId,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc);
