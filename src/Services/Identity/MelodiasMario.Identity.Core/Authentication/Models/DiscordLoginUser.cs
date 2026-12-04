namespace MelodiasMario.Identity.Core.Authentication.Models;

/// <summary>
/// Identity metadata returned by Discord after authorization.
/// </summary>
public sealed record DiscordLoginUser(
    ulong DiscordUserId,
    string Username,
    string? GlobalName,
    string? Avatar);
