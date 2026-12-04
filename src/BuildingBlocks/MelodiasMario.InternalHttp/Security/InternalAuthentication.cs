using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.InternalHttp.Security;

public static class InternalAuthentication
{
    public const string Scheme = "InternalService";
    public const string Policy = "InternalService";
    private const int SkewSeconds = 5;

    public static bool Register(IServiceCollection services, IConfiguration configuration, string audience,
        params string[] allowedCallers)
    {
        if (!configuration.GetValue<bool>("InternalAuth:Enabled"))
            return false;

        var keys = new Dictionary<string, SecurityKey>(StringComparer.Ordinal);
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in configuration.GetSection("InternalAuth:Callers").GetChildren())
        {
            if (!allowedCallers.Contains(entry.Key, StringComparer.Ordinal))
                throw new InvalidOperationException($"Caller {entry.Key} is not allowed for {audience}.");
            var key = InternalTokenIssuer.ReadKey(entry.Value, entry.Path);
            if (!fingerprints.Add(Convert.ToHexString(SHA256.HashData(key))))
                throw new InvalidOperationException("Internal caller credentials must be distinct.");
            keys.Add(entry.Key, new SymmetricSecurityKey(key));
        }
        if (keys.Count == 0)
            throw new InvalidOperationException("Internal authentication requires at least one configured caller.");

        services.AddAuthentication().AddJwtBearer(Scheme, options =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;
            options.SaveToken = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuers = keys.Keys,
                ValidateAudience = true,
                ValidAudience = audience,
                IgnoreTrailingSlashWhenValidatingAudience = false,
                RequireAudience = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                TryAllIssuerSigningKeys = false,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                // Bind the signing key to the claimed issuer; never try another caller's key.
                IssuerSigningKeyResolver = (_, token, _, _) =>
                    token is not null && keys.TryGetValue(token.Issuer, out var key)
                        ? new[] { key } : Array.Empty<SecurityKey>(),
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.FromSeconds(SkewSeconds)
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    if (context.Principal is not { } principal || !HasBoundedLifetime(principal)
                        || !HasValidActorShape(principal))
                        context.Fail("Invalid internal token claims.");
                    return Task.CompletedTask;
                }
            };
        });
        services.AddAuthorizationBuilder().AddPolicy(Policy, policy =>
            policy.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser());
        return true;
    }

    public static bool HasDelegatedGuild(ClaimsPrincipal caller, ulong guildId)
        => guildId != 0 && HasValidActorShape(caller)
            && TrySingleId(caller, InternalTokenIssuer.ActorClaim, out _)
            && TrySingleId(caller, InternalTokenIssuer.GuildClaim, out var tokenGuild)
            && tokenGuild == guildId;

    private static bool HasValidActorShape(ClaimsPrincipal caller)
    {
        var actors = caller.FindAll(InternalTokenIssuer.ActorClaim).ToArray();
        var guilds = caller.FindAll(InternalTokenIssuer.GuildClaim).ToArray();
        return (actors.Length == 0 && guilds.Length == 0)
            || (TrySingleId(caller, InternalTokenIssuer.ActorClaim, out _)
                && TrySingleId(caller, InternalTokenIssuer.GuildClaim, out _));
    }

    private static bool TrySingleId(ClaimsPrincipal caller, string type, out ulong value)
    {
        value = 0;
        var claims = caller.FindAll(type).ToArray();
        return claims.Length == 1
            && ulong.TryParse(claims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value != 0;
    }

    private static bool HasBoundedLifetime(ClaimsPrincipal caller)
    {
        var issued = caller.FindAll(JwtRegisteredClaimNames.Iat).ToArray();
        var expires = caller.FindAll(JwtRegisteredClaimNames.Exp).ToArray();
        if (issued.Length != 1 || expires.Length != 1
            || !long.TryParse(issued[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var iat)
            || !long.TryParse(expires[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var exp))
            return false;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return iat > 0 && iat <= now + SkewSeconds && exp > iat
            && exp - iat <= InternalTokenIssuer.LifetimeSeconds;
    }
}
