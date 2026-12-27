using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Applies position changes under the same reservation and mutation gate as other audio controls.</summary>
public sealed class PlaybackPositionController(
    SessionBoundPlaybackExecutor playbackExecutor,
    IPlaybackControlSessions sessions,
    IPlaybackControlTransport transport,
    IPlaybackControlPersistence persistence)
{
    internal Task<PlaybackControlOutcome> ChangeAsync(
        PlaybackControlTarget target,
        PlaybackPositionOperation operation,
        TimeSpan amount,
        Guid? expectedPlaybackOperationId,
        CancellationToken cancellationToken) =>
        playbackExecutor.ExecuteAsync(target, operation.ToString().ToLowerInvariant(),
            session => ApplyAsync(session, operation, amount, expectedPlaybackOperationId, cancellationToken),
            (session, outcome) => SaveAsync(session, outcome, operation, cancellationToken), cancellationToken);

    private async Task<PlaybackControlOutcome> ApplyAsync(
        PlaybackSession session,
        PlaybackPositionOperation operation,
        TimeSpan amount,
        Guid? expectedPlaybackOperationId,
        CancellationToken cancellationToken)
    {
        if (sessions.HasPendingFilterChange(session))
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.FilterChangePending);
        }

        var attempt = sessions.GetReadyAttemptId(session);
        if (expectedPlaybackOperationId.HasValue && attempt != expectedPlaybackOperationId)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Superseded);
        }

        var track = transport.ReadTrack(session.Player);
        if (track is null)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.NoTrack);
        }

        if (!track.IsSeekable || track.IsLiveStream || track.Duration <= TimeSpan.Zero)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.TrackNotSeekable);
        }

        if (sessions.GetReadyOccurrence(session) is not { } occurrence)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Busy);
        }

        if (occurrence.AttemptId != attempt || sessions.HasPendingFilterChange(session))
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.Superseded);
        }

        if (operation == PlaybackPositionOperation.Seek && amount >= track.Duration)
        {
            return new PlaybackControlOutcome(PlaybackControlStatus.PositionOutsideTrack);
        }

        var (position, clamped) = ResolvePosition(operation, amount, track);
        cancellationToken.ThrowIfCancellationRequested();
        await transport.SeekAsync(session.Player, position, cancellationToken).ConfigureAwait(false);
        ValidateOccurrence(session, occurrence);

        return new PlaybackControlOutcome(PlaybackControlStatus.Applied, track with
        {
            Position = position
        })
        {
            Occurrence = occurrence,
            WasClamped = clamped
        };
    }

    private Task SaveAsync(PlaybackSession session, PlaybackControlOutcome outcome, PlaybackPositionOperation operation, CancellationToken cancellationToken)
    {
        if (outcome.Occurrence is not { } occurrence || outcome.Track is not { } track)
        {
            throw new PlaybackSessionExpiredException();
        }

        ValidateOccurrence(session, occurrence);

        return operation == PlaybackPositionOperation.Restart
            ? persistence.SaveRestartAsync(session.GuildId, track.IsPaused, cancellationToken)
            : persistence.SaveSeekAsync(session.GuildId, track.Position, track.IsPaused, cancellationToken);
    }

    private void ValidateOccurrence(PlaybackSession session, PlaybackOccurrence occurrence)
    {
        if (sessions.GetReadyOccurrence(session) != occurrence || sessions.HasPendingFilterChange(session))
        {
            throw new PlaybackSessionExpiredException();
        }
    }

    private static (TimeSpan Position, bool Clamped) ResolvePosition(
        PlaybackPositionOperation operation, TimeSpan amount, CurrentTrackSnapshot track)
    {
        if (operation == PlaybackPositionOperation.Restart)
        {
            return (TimeSpan.Zero, false);
        }

        if (operation == PlaybackPositionOperation.Seek)
        {
            return (amount, false);
        }

        // Keep relative moves inside the track, including tracks shorter than one millisecond.
        var last = TimeSpan.FromTicks(Math.Max(0, track.Duration.Ticks - TimeSpan.TicksPerMillisecond));
        if (operation == PlaybackPositionOperation.Forward && amount > last - track.Position)
        {
            return (last, true);
        }

        var requested = operation == PlaybackPositionOperation.Forward
            ? track.Position + amount
            : track.Position - amount;
        var bounded = TimeSpan.FromTicks(Math.Clamp(requested.Ticks, 0, last.Ticks));
        return (bounded, requested != bounded);
    }
}
