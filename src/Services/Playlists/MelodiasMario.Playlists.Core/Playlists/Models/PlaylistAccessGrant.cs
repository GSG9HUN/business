namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Membership and premium status observed by Identity for the requested guild and actor.</summary>
public sealed record PlaylistAccessGrant(
    bool IsMember,
    bool IsPremium,
    DateTimeOffset CheckedAtUtc,
    DateTimeOffset? PremiumUntilUtc
);
