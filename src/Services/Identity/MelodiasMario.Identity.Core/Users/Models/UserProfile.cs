namespace MelodiasMario.Identity.Core.Users.Models;

/// <summary>
/// Persisted Discord identity metadata, independent of HTTP and Discord CDN presentation.
/// </summary>
public sealed record UserProfile(
    ulong DiscordUserId,
    string Username,
    string? GlobalName,
    string? AvatarHash,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastLoginAtUtc);
