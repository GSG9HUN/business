using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MelodiasMario.Identity.Core.Authentication;
using MelodiasMario.Identity.Core.Authentication.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.Identity.Infrastructure.Authentication;

/// <summary>
/// Signs mobile access tokens using the existing issuer, audience and claim contract.
/// </summary>
public sealed class AppTokenService : ITokenService
{
    private static readonly JwtSecurityTokenHandler TokenHandler = new();
    private readonly IOptions<AppAuthOptions> _appAuthOptions;

    public AppTokenService(IOptions<AppAuthOptions> appAuthOptions)
    {
        _appAuthOptions = appAuthOptions;
    }

    public string CreateAccessToken(Guid sessionId, ulong discordUserId)
    {
        var appAuthOptions = _appAuthOptions.Value;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(appAuthOptions.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, discordUserId.ToString()),
            new Claim("sid", sessionId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: appAuthOptions.Issuer,
            audience: appAuthOptions.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddSeconds(AuthSession.AccessTokenLifetimeSeconds),
            signingCredentials: credentials);

        return TokenHandler.WriteToken(token);
    }

    public string CreateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    public string HashRefreshToken(string refreshToken)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));

        return Convert.ToHexString(hash);
    }
}
