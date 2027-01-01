using MelodiasMario.MobileGateway.Core.GuildSettings.Models;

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

/// <summary>Represents management access returned by Playback.</summary>
public sealed record GuildSettingsAccess(string Name, bool CanManage, IReadOnlyList<GuildSettingsRole> Roles)
{
    /// <summary>Retains the existing validation API while using the gateway edit policy.</summary>
    public string? Validate(GuildSettingsChange change) => change.ToEdit().Validate(CanManage, Roles.Select(role => role.Id));
}

public sealed record GuildSettingsRole(string Id, string Name);

/// <summary>Preserves the mobile and durable command JSON shape for a settings change.</summary>
public sealed record GuildSettingsChange(string Setting, bool? Enabled = null, string? RoleId = null)
{
    /// <summary>Checks structural validity without an owner request.</summary>
    public bool IsWellFormed() => ToEdit().IsWellFormed();

    /// <summary>Converts transport fields into an application edit.</summary>
    internal GuildSettingsEdit ToEdit() => new(Setting, Enabled, RoleId);
}

public sealed record GuildMusicControlSettingsRecord(bool VoteSkipEnabled, ulong? DjRoleId);

public sealed record PresetPage(int Page, int Pages, string[] Names);
