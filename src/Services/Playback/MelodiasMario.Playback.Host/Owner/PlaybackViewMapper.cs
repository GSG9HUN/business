using MelodiasMario.Playback.Contracts.Owner.V1;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Fixes the internal JSON fields independently of additions to application models.</summary>
internal static class PlaybackViewMapper
{
    /// <summary>Preserves null slots for tracks whose encoding is unsupported.</summary>
    internal static TrackMetadata? Track(DecodedTrack? track) =>
        track is null ? null : new TrackMetadata(
            track.Title,
            track.Author,
            track.Identifier,
            track.SourceName,
            track.Uri,
            track.ArtworkUri,
            track.Duration,
            track.IsSeekable,
            track.IsLiveStream
        );

    /// <summary>Maps the queue capture outcome, including an empty item list on failure.</summary>
    internal static QueueCaptureReply Capture(QueueCapture capture)
    {
        var result = capture.Result;
        var items = capture.Snapshot?.Tracks.Select(track => new CapturedItem(track.OccurrenceId, track.Identifier, track.Url))
            .ToArray();

        return new QueueCaptureReply(result.ErrorCode, result.TrackNumber, result.Duration, result.ArtworkUri, items ?? []);
    }

    /// <summary>Maps the confirmed playback checkpoint and vote projection.</summary>
    internal static object State(PlaybackStateRecord state) => new
    {
        state.GuildId,
        state.IsRepeating,
        state.IsRepeatingList,
        state.CurrentTrackIdentifier,
        state.QueueItemId,
        state.UpdatedAtUtc,
        state.IsPaused,
        state.PositionSeconds,
        state.PositionUpdatedAtUtc,
        state.VolumePercent,
        state.AudioEffectsJson,
        state.SkipVoteCount,
        state.SkipVotesRequired,
        state.SkipVotesUpdatedAtUtc
    };

    /// <summary>Maps one queue occurrence with its batch and attempt identity.</summary>
    internal static object QueueItem(QueueItemRecord item) => new
    {
        item.Id,
        item.GuildId,
        item.Position,
        item.TrackIdentifier,
        item.SourceQuery,
        item.SourceSearchMode,
        item.RequestedBy,
        State = (short)item.State,
        item.BatchId,
        item.BatchItemId,
        item.AddedAtUtc,
        item.PlayedAtUtc,
        item.SkippedAtUtc,
        item.EnqueueGroupId,
        item.RequestedByDisplayName,
        item.BatchPosition,
        item.PlaybackOperationId
    };

    /// <summary>Maps voice presence for the keyed guild inventory.</summary>
    internal static object Presence(GuildBotStatusRecord status) => new
    {
        status.GuildId,
        status.IsConnectedToVoice,
        status.ConnectedVoiceChannelName,
        status.ConnectedVoiceUserCount,
        status.UpdatedAtUtc
    };

    /// <summary>Maps selectable roles and the current guild control settings.</summary>
    internal static object Settings(GuildSettingsSnapshot settings) => new
    {
        Access = new
        {
            settings.Access.Name,
            settings.Access.CanManage,
            Roles = settings.Access.Roles.Select(role => new { role.Id, role.Name })
        },
        settings.Persistent,
        settings.Autoplay,
        Controls = new
        {
            settings.Controls.VoteSkipEnabled,
            settings.Controls.DjRoleId
        }
    };

    /// <summary>Maps the one-based page number and available preset names.</summary>
    internal static object Presets(PresetPage presets) => new { presets.Page, presets.Pages, presets.Names };
}
