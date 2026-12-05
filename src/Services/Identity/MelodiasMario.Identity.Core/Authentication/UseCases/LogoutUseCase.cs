namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Revokes an existing refresh session. An unknown refresh token is a no-op.
/// </summary>
public sealed class LogoutUseCase
{
    private readonly ITokenService _tokenService;
    private readonly IAuthSessionRepository _sessionRepository;

    public LogoutUseCase(ITokenService tokenService, IAuthSessionRepository sessionRepository)
    {
        _tokenService = tokenService;
        _sessionRepository = sessionRepository;
    }

    public async Task ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        var session = await _sessionRepository.GetByRefreshTokenHashAsync(refreshTokenHash, cancellationToken);

        if (session is not null)
        {
            await _sessionRepository.RevokeAsync(session.SessionId, cancellationToken);
        }
    }
}
