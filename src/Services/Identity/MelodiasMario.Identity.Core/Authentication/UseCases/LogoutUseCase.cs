namespace MelodiasMario.Identity.Core.Authentication.UseCases;

/// <summary>
/// Revokes an existing refresh session. An unknown refresh token is a no-op.
/// </summary>
public sealed class LogoutUseCase : ILogoutUseCase
{
    private readonly ITokenService _tokenService;
    private readonly IAuthSessionRepository _authSessionRepository;

    public LogoutUseCase(ITokenService tokenService, IAuthSessionRepository authSessionRepository)
    {
        _tokenService = tokenService;
        _authSessionRepository = authSessionRepository;
    }

    public async Task ExecuteAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        var session = await _authSessionRepository.GetByRefreshTokenHashAsync(refreshTokenHash, cancellationToken);

        if (session is not null)
        {
            await _authSessionRepository.RevokeAsync(session.SessionId, cancellationToken);
        }
    }
}
