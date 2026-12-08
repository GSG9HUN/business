namespace MelodiasMario.Identity.Contracts;

/// <summary>Identity observation for a single delegated request. The caller bounds its lifetime.</summary>
public sealed record PlaylistAccessReply(
    ulong GuildId, ulong UserId, bool IsPremium, bool IsMember,
    DateTimeOffset CheckedAtUtc, DateTimeOffset? PremiumUntilUtc);
