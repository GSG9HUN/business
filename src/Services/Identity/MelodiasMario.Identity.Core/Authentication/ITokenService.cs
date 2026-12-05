namespace MelodiasMario.Identity.Core.Authentication;

/// <summary>
/// Signs mobile access tokens and creates and hashes opaque refresh tokens.
/// </summary>
public interface ITokenService
{
    string CreateAccessToken(Guid sessionId, ulong discordUserId);

    string CreateRefreshToken();

    string HashRefreshToken(string refreshToken);
}
