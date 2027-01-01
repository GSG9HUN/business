using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Constants;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.InternalHttp.Security;

/// <summary>
/// Creates short-lived tokens restricted to a single destination service.
/// </summary>
public static class InternalTokenIssuer
{
    internal const int LifetimeSeconds = 60;

    /// <summary>Identifies the user delegated to act in a guild.</summary>
    public const string ActorClaim = "actor_id";

    /// <summary>Scopes the delegated user to one guild.</summary>
    public const string GuildClaim = "guild_id";

    private const int MinimumKeyLength = 32;

    /// <summary>Issues a short-lived internal token with an optional user or guild delegation.</summary>
    public static string Create(
        string caller,
        string audience,
        byte[] key,
        InternalActor? actor = null,
        ulong? subject = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caller);
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length < MinimumKeyLength)
        {
            throw new ArgumentException("Internal signing keys must contain at least 32 bytes.", nameof(key));
        }

        if (actor is { UserId: AppConstants.InvalidId } or { GuildId: AppConstants.InvalidId })
        {
            throw new ArgumentException("Delegated identifiers must be nonzero.", nameof(actor));
        }

        var now = DateTimeOffset.UtcNow;
        var issuedAt = now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Iat, issuedAt, ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        if (subject.HasValue)
        {
            if (subject == AppConstants.InvalidId || actor is not null)
            {
                throw new ArgumentException("A user-only delegation requires a nonzero subject and no guild actor.");
            }

            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, subject.Value.ToString(CultureInfo.InvariantCulture)));
        }

        if (actor is not null)
        {
            claims.Add(new Claim(ActorClaim, actor.UserId.ToString(CultureInfo.InvariantCulture)));
            claims.Add(new Claim(GuildClaim, actor.GuildId.ToString(CultureInfo.InvariantCulture)));
        }

        var credentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: caller,
            audience: audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddSeconds(LifetimeSeconds).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Decodes the signing key and rejects keys below the minimum byte length.</summary>
    internal static byte[] ReadKey(string? encoded, string setting)
    {
        byte[] key;

        try
        {
            key = Convert.FromBase64String(encoded ?? string.Empty);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"Invalid base64 key at {setting}.");
        }

        if (key.Length < MinimumKeyLength)
        {
            throw new InvalidOperationException($"At least 32 random key bytes required at {setting}.");
        }

        return key;
    }
}
