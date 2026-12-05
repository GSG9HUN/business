using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using MelodiasMario.Identity.Infrastructure.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MelodiasMario.Identity.Tests.Authentication;

public sealed class AppTokenServiceTests
{
    [Fact]
    public void CreateAccessToken_PreservesPublicSignatureClaimsAndLifetime()
    {
        var appAuthOptions = new AppAuthOptions
        {
            Issuer = "fixture-issuer",
            Audience = "fixture-audience",
            SigningKey = "fixture-only-signing-key-with-at-least-32-bytes"
        };

        var appTokenService = new AppTokenService(Options.Create(appAuthOptions));
        var sessionId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var token = appTokenService.CreateAccessToken(sessionId, 42);

        var handler = new JwtSecurityTokenHandler
        {
            MapInboundClaims = false
        };

        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidIssuer = appAuthOptions.Issuer,
            ValidAudience = appAuthOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(appAuthOptions.SigningKey)),
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        }, out var validatedToken);

        Assert.Equal("42", principal.FindFirst("sub")?.Value);
        Assert.Equal(sessionId.ToString(), principal.FindFirst("sid")?.Value);
        Assert.True(Guid.TryParse(principal.FindFirst("jti")?.Value, out _));
        Assert.InRange(validatedToken.ValidTo, now.AddSeconds(899), DateTime.UtcNow.AddSeconds(900));
    }

    [Fact]
    public void CreateRefreshToken_Uses64RandomBytesAndSha256Hash()
    {
        var appTokenService = new AppTokenService(Options.Create(new AppAuthOptions()));

        var token = appTokenService.CreateRefreshToken();
        var hash = appTokenService.HashRefreshToken(token);

        Assert.Equal(64, Convert.FromBase64String(token).Length);
        Assert.NotEqual(token, appTokenService.CreateRefreshToken());
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), hash);
    }
}
