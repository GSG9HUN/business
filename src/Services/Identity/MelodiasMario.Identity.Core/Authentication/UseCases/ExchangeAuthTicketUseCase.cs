using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Exchanges a one-time login ticket for a persisted mobile session.
/// </summary>
public sealed class ExchangeAuthTicketUseCase : IExchangeAuthTicketUseCase
{
    private readonly IAuthTicketStore _authTicketStore;
    private readonly ITokenService _tokenService;
    private readonly IAuthSessionRepository _authSessionRepository;

    public ExchangeAuthTicketUseCase(
        IAuthTicketStore authTicketStore,
        ITokenService tokenService,
        IAuthSessionRepository authSessionRepository)
    {
        _authTicketStore = authTicketStore;
        _tokenService = tokenService;
        _authSessionRepository = authSessionRepository;
    }

    public async Task<AuthSession?> ExecuteAsync(string ticket, CancellationToken cancellationToken)
    {
        if (!_authTicketStore.Consume(ticket, out var discordUserId))
        {
            return null;
        }

        var sessionId = Guid.NewGuid();
        var refreshToken = _tokenService.CreateRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(AuthSession.RefreshTokenLifetimeDays);
        var expiresAtMillis = DateTimeOffset.UtcNow.AddSeconds(AuthSession.AccessTokenLifetimeSeconds)
            .ToUnixTimeMilliseconds();

        await _authSessionRepository.CreateAsync(
            sessionId,
            discordUserId,
            refreshTokenHash,
            refreshExpiresAt,
            cancellationToken);

        var accessToken = _tokenService.CreateAccessToken(sessionId, discordUserId);

        return new AuthSession(
            accessToken,
            refreshToken,
            AuthSession.AccessTokenLifetimeSeconds,
            expiresAtMillis);
    }
}
