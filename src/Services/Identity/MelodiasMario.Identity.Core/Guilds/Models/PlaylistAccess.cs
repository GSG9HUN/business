namespace MelodiasMario.Identity.Core.Guilds.Models;

/// <summary>Access observed for one playlist request, including the original expiry for downstream caching.</summary>
public sealed record PlaylistAccess(bool IsPremium, bool IsMember, DateTimeOffset CheckedAtUtc, DateTimeOffset? PremiumUntilUtc);
