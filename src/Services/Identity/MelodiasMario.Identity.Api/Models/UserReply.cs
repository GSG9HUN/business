namespace MelodiasMario.Identity.Api.Models;

/// <summary>Discord identity metadata presented to the mobile gateway.</summary>
internal sealed record UserReply(
    ulong DiscordUserId,
    string Username,
    string? GlobalName,
    string? AvatarHash,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastLoginAtUtc
);
