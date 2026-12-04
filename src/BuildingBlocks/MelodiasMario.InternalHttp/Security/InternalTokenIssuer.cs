using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.InternalHttp.Security;

public static class InternalTokenIssuer
{
    internal const int LifetimeSeconds = 60;
    internal const string ActorClaim = "actor_id";
    internal const string GuildClaim = "guild_id";

    public static string Create(string caller, string audience, byte[] key, InternalActor? actor = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caller);
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length < 32)
            throw new ArgumentException("Internal signing keys must contain at least 32 bytes.", nameof(key));
        if (actor is { UserId: 0 } or { GuildId: 0 })
            throw new ArgumentException("Delegated identifiers must be nonzero.", nameof(actor));

        var now = DateTimeOffset.UtcNow;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        if (actor is not null)
        {
            claims.Add(new(ActorClaim, actor.UserId.ToString(CultureInfo.InvariantCulture)));
            claims.Add(new(GuildClaim, actor.GuildId.ToString(CultureInfo.InvariantCulture)));
        }

        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: caller, audience: audience, claims: claims,
            notBefore: now.UtcDateTime, expires: now.AddSeconds(LifetimeSeconds).UtcDateTime,
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256)));
    }

    internal static byte[] ReadKey(string? encoded, string setting)
    {
        byte[] key;
        try { key = Convert.FromBase64String(encoded ?? ""); }
        catch (FormatException) { throw new InvalidOperationException($"Invalid base64 key at {setting}."); }
        if (key.Length < 32)
            throw new InvalidOperationException($"At least 32 random key bytes required at {setting}.");
        return key;
    }
}
