namespace MelodiasMario.Playback.Contracts.GuildSettings;

/// <summary>Role identifiers stay strings to preserve snowflake precision on mobile.</summary>
public sealed record GuildSettingsContract(string GuildName, bool CanManage, IReadOnlyList<GuildRoleContract> Roles,
    bool Persistent, bool Autoplay, bool VoteSkip, string? DjRoleId);
