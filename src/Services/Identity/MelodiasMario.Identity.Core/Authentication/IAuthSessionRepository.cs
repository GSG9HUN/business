using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Persists refresh sessions and performs conditional rotation against the current hash.
/// </summary>
public interface IAuthSessionRepository
{
    Task CreateAsync(
        Guid sessionId,
        ulong discordUserId,
        string refreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken);

    Task<StoredAuthSession?> GetByRefreshTokenHashAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken);

    /// <summary>
    /// Atomically rotates only a matching, unrevoked and unexpired session.
    /// </summary>
    Task<bool> RotateRefreshTokenAsync(
        Guid sessionId,
        string currentRefreshTokenHash,
        string newRefreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken);

    Task RevokeAsync(Guid sessionId, CancellationToken cancellationToken);
}
