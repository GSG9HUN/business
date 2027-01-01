namespace MelodiasMario.Identity.Api.Models;

/// <summary>Membership visible to a signed user.</summary>
internal sealed record GuildReply(
    ulong GuildId,
    string Name,
    string? IconHash,
    ulong Permissions,
    bool IsOwner,
    DateTimeOffset LastSeenAtUtc
);
