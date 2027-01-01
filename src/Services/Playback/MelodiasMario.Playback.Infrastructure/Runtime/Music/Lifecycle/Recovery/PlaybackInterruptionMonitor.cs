using System.Diagnostics;
using Lavalink4NET.Players;
using Lavalink4NET.Protocol.Payloads;
using Lavalink4NET.Protocol.Payloads.Events;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Observed voice loss during active media until Lavalink confirms advancing position.</summary>
public sealed class PlaybackInterruptionMonitor(GuildPlaybackSessions sessions, ILogger<PlaybackInterruptionMonitor> logger)
{
    private sealed record Outage(long Item, long Generation, long Started, DateTimeOffset? Last, TimeSpan? Position);
    private readonly Dictionary<ulong, Outage> _outages = [];
    private readonly object _sync = new();

    internal void Forget(ulong guildId)
    {
        lock (_sync)
        {
            _outages.Remove(guildId);
        }
    }

    internal void Observe(IPayload? payload)
    {
        if (payload is WebSocketClosedEventPayload closed && sessions.CaptureCurrent(closed.GuildId) is { } lost)
        {
            Disconnected(lost);
        }
        else if (payload is PlayerUpdatePayload update && sessions.CaptureCurrent(update.GuildId) is { } current)
        {
            Sample(current, update.State);
        }
    }

    internal void Disconnected(PlaybackSession session) => Sample(session, null);

    private void Sample(PlaybackSession session, PlayerStateModel? state)
    {
        if (!sessions.IsCurrent(session))
        {
            return;
        }

        var item = sessions.GetReadyQueueItemId(session);
        if (session.Player.State != PlayerState.Playing || item is null)
        {
            if (session.Player.State == PlayerState.Paused || session.Player.CurrentTrack is null)
            {
                Forget(session.GuildId);
            }
            return;
        }

        var started = ObserveSample(session.GuildId, item.Value, session.Generation, state, Stopwatch.GetTimestamp());
        if (started.HasValue)
        {
            RecoveryMetrics.Record("playback_interruption", "observed", started.Value);
            logger.LogInformation("Playback progression restored. Guild={GuildId} Generation={Generation} ObservedInterruptionMs={DurationMs}",
                session.GuildId, session.Generation, Stopwatch.GetElapsedTime(started.Value).TotalMilliseconds);
        }
    }

    internal long? ObserveSample(ulong guildId, long item, long generation, PlayerStateModel? state, long now)
    {
        lock (_sync)
        {
            _outages.TryGetValue(guildId, out var prior);
            if (prior is not null && prior.Generation > generation)
            {
                return null;
            }

            if (prior is not null && prior.Item != item)
            {
                _outages.Remove(guildId);
                prior = null;
            }

            if (prior?.Generation == generation && (state is null || state.AbsoluteTimestamp <= prior.Last))
            {
                return null;
            }

            if (state is not { IsConnected: true })
            {
                _outages[guildId] = new(item, generation, prior?.Started ?? now, state?.AbsoluteTimestamp ?? prior?.Last, state?.Position);
                return null;
            }

            if (prior is null)
            {
                return null;
            }

            if (generation != prior.Generation || prior.Position is null || state.Position <= prior.Position)
            {
                _outages[guildId] = prior with
                {
                    Generation = generation,
                    Last = state.AbsoluteTimestamp,
                    Position = state.Position
                };
                return null;
            }

            _outages.Remove(guildId);
            return prior.Started;
        }
    }
}
