namespace MelodiasMario.Identity.Contracts;

/// <summary>Complete Discord roster supplied only by the authenticated Playback owner.</summary>
public sealed record GuildMembershipSnapshot(
    string Name,
    string? IconHash,
    ulong OwnerId,
    Dictionary<ulong, ulong> PermissionsByUser);
