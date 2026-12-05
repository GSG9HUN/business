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
    private readonly IOptions<AppAuthOptions> _options;

    public AppTokenService(IOptions<AppAuthOptions> options)
    {
        _options = options;
    }

    public string CreateAccessToken(Guid sessionId, ulong discordUserId)
    {
        var options = _options.Value;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, discordUserId.ToString()),
            new Claim("sid", sessionId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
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
