using MelodiasMario.Identity.Core.Authentication.Models;

namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Exchanges a one-time login ticket for a persisted mobile session.
/// </summary>
public sealed class ExchangeAuthTicketUseCase
{
    private readonly IAuthTicketStore _ticketStore;
    private readonly ITokenService _tokenService;
    private readonly IAuthSessionRepository _sessionRepository;

    public ExchangeAuthTicketUseCase(
        IAuthTicketStore ticketStore,
        ITokenService tokenService,
        IAuthSessionRepository sessionRepository)
    {
        _ticketStore = ticketStore;
        _tokenService = tokenService;
        _sessionRepository = sessionRepository;
    }

    public async Task<AuthSession?> ExecuteAsync(string ticket, CancellationToken cancellationToken)
    {
        if (!_ticketStore.Consume(ticket, out var discordUserId))
        {
            return null;
        }

        var sessionId = Guid.NewGuid();
        var refreshToken = _tokenService.CreateRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(AuthSession.RefreshTokenLifetimeDays);
        var expiresAtMillis = DateTimeOffset.UtcNow.AddSeconds(AuthSession.AccessTokenLifetimeSeconds)
            .ToUnixTimeMilliseconds();

        await _sessionRepository.CreateAsync(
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
