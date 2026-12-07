using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Rotates the stored refresh token before issuing new access and refresh tokens.
/// </summary>
public sealed class RefreshSessionUseCase : IRefreshSessionUseCase
{
    private readonly ITokenService _tokenService;
    private readonly IAuthSessionRepository _authSessionRepository;

    public RefreshSessionUseCase(ITokenService tokenService, IAuthSessionRepository authSessionRepository)
    {
        _tokenService = tokenService;
        _authSessionRepository = authSessionRepository;
    }

    public async Task<AuthSession?> ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var currentHash = _tokenService.HashRefreshToken(refreshToken);
        var session = await _authSessionRepository.GetByRefreshTokenHashAsync(currentHash, cancellationToken);

        if (session is null
            || session.RevokedAtUtc is not null
            || session.RefreshTokenExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            return null;
        }

        var newRefreshToken = _tokenService.CreateRefreshToken();
        var newHash = _tokenService.HashRefreshToken(newRefreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(AuthSession.RefreshTokenLifetimeDays);
        var expiresAtMillis = DateTimeOffset.UtcNow.AddSeconds(AuthSession.AccessTokenLifetimeSeconds)
            .ToUnixTimeMilliseconds();

        var rotated = await _authSessionRepository.RotateRefreshTokenAsync(
            session.SessionId,
            currentHash,
            newHash,
            refreshExpiresAt,
            cancellationToken);

        if (!rotated)
        {
            return null;
        }

        var accessToken = _tokenService.CreateAccessToken(session.SessionId, session.DiscordUserId);

        return new AuthSession(
            accessToken,
            newRefreshToken,
            AuthSession.AccessTokenLifetimeSeconds,
            expiresAtMillis);
    }
}
