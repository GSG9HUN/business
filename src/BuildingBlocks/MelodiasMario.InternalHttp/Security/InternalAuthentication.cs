using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.InternalHttp.Security;

/// <summary>
/// Registers and validates credentials issued for internal service-to-service requests.
/// </summary>
public static class InternalAuthentication
{
    public const string Scheme = "InternalService";
    public const string Policy = "InternalService";

    private const int SkewSeconds = 5;

    public static bool Register(
        IServiceCollection services,
        IConfiguration configuration,
        string audience,
        params string[] allowedCallers)
    {
        if (!configuration.GetValue<bool>("InternalAuth:Enabled"))
        {
            return false;
        }

        var signingKeys = ReadSigningKeys(configuration, audience, allowedCallers);

        services.AddAuthentication()
            .AddJwtBearer(Scheme, options =>
            {
                ConfigureAuthentication(options, audience, signingKeys);
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policy, policy =>
            {
                policy.AddAuthenticationSchemes(Scheme);
                policy.RequireAuthenticatedUser();
            });

        return true;
    }

    /// <summary>
    /// Checks the signed delegation only. The destination must authorize actual resource access separately.
    /// </summary>
    public static bool HasDelegatedGuild(ClaimsPrincipal caller, ulong guildId)
    {
        if (guildId == 0 || !HasValidActorShape(caller))
        {
            return false;
        }

        return TrySingleId(caller, InternalTokenIssuer.ActorClaim, out _)
            && TrySingleId(caller, InternalTokenIssuer.GuildClaim, out var tokenGuild)
            && tokenGuild == guildId;
    }

    /// <summary>
    /// Resolves the signed actor only when the requested guild matches the delegation.
    /// </summary>
    public static bool TryGetDelegatedActor(ClaimsPrincipal caller, ulong guildId, out ulong discordUserId)
    {
        discordUserId = 0;
        return HasDelegatedGuild(caller, guildId)
            && TrySingleId(caller, InternalTokenIssuer.ActorClaim, out discordUserId);
    }

    private static Dictionary<string, SecurityKey> ReadSigningKeys(
        IConfiguration configuration,
        string audience,
        string[] allowedCallers)
    {
        var signingKeys = new Dictionary<string, SecurityKey>(StringComparer.Ordinal);
        var fingerprints = new HashSet<string>(StringComparer.Ordinal);
        var callerSettings = configuration.GetSection("InternalAuth:Callers").GetChildren();

        foreach (var entry in callerSettings)
        {
            if (!allowedCallers.Contains(entry.Key, StringComparer.Ordinal))
            {
                throw new InvalidOperationException($"Caller {entry.Key} is not allowed for {audience}.");
            }

            var key = InternalTokenIssuer.ReadKey(entry.Value, entry.Path);
            var fingerprint = Convert.ToHexString(SHA256.HashData(key));

            if (!fingerprints.Add(fingerprint))
            {
                throw new InvalidOperationException("Internal caller credentials must be distinct.");
            }

            signingKeys.Add(entry.Key, new SymmetricSecurityKey(key));
        }

        if (signingKeys.Count == 0)
        {
            throw new InvalidOperationException("Internal authentication requires at least one configured caller.");
        }

        return signingKeys;
    }

    private static void ConfigureAuthentication(
        JwtBearerOptions options,
        string audience,
        Dictionary<string, SecurityKey> signingKeys)
    {
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.SaveToken = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = signingKeys.Keys,
            ValidateAudience = true,
            ValidAudience = audience,
            IgnoreTrailingSlashWhenValidatingAudience = false,
            RequireAudience = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            TryAllIssuerSigningKeys = false,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            IssuerSigningKeyResolver = (_, token, _, _) => ResolveSigningKeys(token, signingKeys),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(SkewSeconds)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = ValidateClaimsAsync
        };
    }

    private static IEnumerable<SecurityKey> ResolveSigningKeys(
        SecurityToken? token,
        Dictionary<string, SecurityKey> signingKeys)
    {
        // Never allow a caller to authenticate with another caller's key.
        if (token is not null && signingKeys.TryGetValue(token.Issuer, out var signingKey))
        {
            return new[] { signingKey };
        }

        return Array.Empty<SecurityKey>();
    }

    private static Task ValidateClaimsAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;

        if (principal is null || !HasBoundedLifetime(principal) || !HasValidActorShape(principal))
        {
            context.Fail("Invalid internal token claims.");
        }

        return Task.CompletedTask;
    }

    private static bool HasValidActorShape(ClaimsPrincipal caller)
    {
        var actors = caller.FindAll(InternalTokenIssuer.ActorClaim).ToArray();
        var guilds = caller.FindAll(InternalTokenIssuer.GuildClaim).ToArray();

        if (actors.Length == 0 && guilds.Length == 0)
        {
            return true;
        }

        return TrySingleId(caller, InternalTokenIssuer.ActorClaim, out _)
            && TrySingleId(caller, InternalTokenIssuer.GuildClaim, out _);
    }

    private static bool TrySingleId(ClaimsPrincipal caller, string claimType, out ulong value)
    {
        value = 0;
        var claims = caller.FindAll(claimType).ToArray();

        if (claims.Length != 1)
        {
            return false;
        }

        return ulong.TryParse(claims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value != 0;
    }

    private static bool HasBoundedLifetime(ClaimsPrincipal caller)
    {
        var issuedClaims = caller.FindAll(JwtRegisteredClaimNames.Iat).ToArray();
        var expirationClaims = caller.FindAll(JwtRegisteredClaimNames.Exp).ToArray();

        if (issuedClaims.Length != 1 || expirationClaims.Length != 1)
        {
            return false;
        }

        if (!long.TryParse(issuedClaims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var issuedAt)
            || !long.TryParse(expirationClaims[0].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var expiresAt))
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        return issuedAt > 0
            && issuedAt <= now + SkewSeconds
            && expiresAt > issuedAt
            && expiresAt - issuedAt <= InternalTokenIssuer.LifetimeSeconds;
    }
}
