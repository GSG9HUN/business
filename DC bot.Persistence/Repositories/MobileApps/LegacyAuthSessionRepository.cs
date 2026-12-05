using DC_bot.Interface.Service.Persistence.MobileApps;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;

namespace DC_bot.Repositories.MobileApps;

/// <summary>
/// Adapts the existing atomic session storage until Identity owns its database.
/// </summary>
public sealed class LegacyAuthSessionRepository : IAuthSessionRepository
{
    private readonly IMobileAppSessionRepository _mobileAppSessionRepository;

    public LegacyAuthSessionRepository(IMobileAppSessionRepository mobileAppSessionRepository)
    {
        _mobileAppSessionRepository = mobileAppSessionRepository;
    }

    public Task CreateAsync(
        Guid sessionId,
        ulong discordUserId,
        string refreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        return _mobileAppSessionRepository.CreateAsync(
            sessionId,
            discordUserId,
            refreshTokenHash,
            expiresAtUtc,
            cancellationToken);
    }

    public async Task<StoredAuthSession?> GetByRefreshTokenHashAsync(
        string refreshTokenHash,
        CancellationToken cancellationToken)
    {
        var session = await _mobileAppSessionRepository.GetByRefreshTokenHashAsync(refreshTokenHash, cancellationToken);

        if (session is null)
        {
            return null;
        }

        return new StoredAuthSession(
            session.SessionId,
            session.DiscordUserId,
            session.RefreshTokenExpiresAtUtc,
            session.RevokedAtUtc);
    }

    public Task<bool> RotateRefreshTokenAsync(
        Guid sessionId,
        string currentRefreshTokenHash,
        string newRefreshTokenHash,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        return _mobileAppSessionRepository.RotateRefreshTokenAsync(
            sessionId,
            currentRefreshTokenHash,
            newRefreshTokenHash,
            expiresAtUtc,
            cancellationToken);
    }

    public Task RevokeAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        return _mobileAppSessionRepository.RevokeAsync(sessionId, cancellationToken);
    }
}
