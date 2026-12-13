namespace MelodiasMario.MobileGateway.Clients.Models;

public record PlaybackStateRecord(
    ulong GuildId,
    bool IsRepeating,
    bool IsRepeatingList,
    string? CurrentTrackIdentifier,
    long? QueueItemId,
    DateTimeOffset UpdatedAtUtc,
    bool IsPaused = false,
    int PositionSeconds = 0,
    DateTimeOffset? PositionUpdatedAtUtc = null,
    int? VolumePercent = null,
    string? AudioEffectsJson = null,
    int? SkipVoteCount = null,
    int? SkipVotesRequired = null,
    DateTimeOffset? SkipVotesUpdatedAtUtc = null);

public sealed record QueueItemRecord(
    long Id,
    ulong GuildId,
    int Position,
    string TrackIdentifier,
    string? SourceQuery,
    string? SourceSearchMode,
    string? RequestedBy,
    QueueItemState State,
    long? BatchId,
    long? BatchItemId,
    DateTimeOffset AddedAtUtc,
    DateTimeOffset? PlayedAtUtc,
    DateTimeOffset? SkippedAtUtc)
{
    public Guid EnqueueGroupId
    {
        get; init;
    }

    public string? RequestedByDisplayName
    {
        get; init;
    }

    public int BatchPosition
    {
        get; init;
    }

    public Guid? PlaybackOperationId
    {
        get; init;
    }
}

public enum QueueItemState : short
{
    Queued = 0,
    Playing = 1,
    Played = 2,
    Skipped = 3,
    Starting = 4
}

public record GuildBotStatusRecord(
    ulong GuildId,
    bool IsConnectedToVoice,
    string? ConnectedVoiceChannelName,
    int ConnectedVoiceUserCount,
    DateTimeOffset UpdatedAtUtc);

public enum RepeatChangeResult
{
    Disabled,
    TrackEnabled,
    ListEnabled,
    Conflict,
    Empty,
    Invalid
}

public sealed record GuildSettingsSnapshot(GuildSettingsAccess Access, bool Persistent,
    bool Autoplay, GuildMusicControlSettingsRecord Controls);

public sealed record GuildSettingsAccess(string Name, bool CanManage, IReadOnlyList<GuildSettingsRole> Roles)
{
    public string? Validate(GuildSettingsChange change)
    {
        if (!change.IsWellFormed())
        {
            return "InvalidGuildSettings";
        }

        if (!CanManage)
        {
            return "ManageGuildRequired";
        }

        return change.Setting == "djRole" && change.RoleId is not null && !Roles.Any(role => role.Id == change.RoleId)
            ? "UnknownGuildRole" : null;
    }
}

public sealed record GuildSettingsRole(string Id, string Name);

public sealed record GuildSettingsChange(string Setting, bool? Enabled = null, string? RoleId = null)
{
    public bool IsWellFormed()
    {
        return Setting switch
        {
            "persistent" or "autoplay" or "voteSkip" => Enabled.HasValue && RoleId is null,
            "djRole" => Enabled is null && (RoleId is null || ulong.TryParse(RoleId, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var roleId) && roleId != 0),
            _ => false
        };
    }
}

public sealed record GuildMusicControlSettingsRecord(bool VoteSkipEnabled, ulong? DjRoleId);

public sealed record PresetPage(int Page, int Pages, string[] Names);
