using System.Text.Json.Nodes;
using Lavalink4NET;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections.Constants;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One monitor per physical SDK connection. Never retransmit failed player commands.</summary>
public sealed class NodeHealth(LavalinkRoutes routes, IHttpClientFactory clients,
    IOptions<AudioServiceOptions> options, TimeProvider time, ILogger<NodeHealth> logger)
{
    private const int FailoverThreshold = 3;
    private const int SupportedMajorVersion = 4;
    private const string VersionField = "version";
    private const string MajorField = "major";
    private const string TrackInfoField = "info";
    private const string StreamField = "isStream";
    private static readonly TimeSpan HealthCheckInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PlaybackStallTimeout = TimeSpan.FromSeconds(30);

    private readonly LavalinkRecoveryClient _recoveryClient = new(routes, clients, options);
    private readonly Dictionary<string, (string Track, long Position, long Since)> _positions = new();
    private NodeSession? _observed;
    private int _failures;

    /// <summary>Samples the active node and attempts failover after repeated failures.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(HealthCheckInterval, time);

        while (await timer.WaitForNextTickAsync(ct))
        {
            try
            {
                await InspectAsync(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("Node health inspection deferred ({Reason})", ex.GetType().Name);
            }
        }
    }

    /// <summary>Switches only after repeated failures on the same session and a compatible backup probe.</summary>
    internal async Task InspectAsync(CancellationToken ct)
    {
        if (routes.Current is not { } current || !routes.Online
            || routes.Other is not { } other)
        {
            return;
        }

        if (!ReferenceEquals(current, _observed))
        {
            _positions.Clear();
            _observed = current;
            _failures = 0;
        }

        var players = await _recoveryClient.ReadPlayersAsync(current, ct);

        if (!ReferenceEquals(current, routes.Current) || !routes.Online)
        {
            return;
        }

        var failed = !Healthy(players);
        _failures = failed ? _failures + 1 : 0;

        if (_failures < FailoverThreshold && routes.CommandFailures < FailoverThreshold)
        {
            return;
        }

        var info = await _recoveryClient.ReadInfoAsync(other, ct);

        if (info?[VersionField]?[MajorField]?.GetValue<int>() == SupportedMajorVersion
            && routes.Switch(current))
        {
            logger.LogWarning("Lavalink health checks failed. Switching to {Host} under the ownership fence.", other.Host);
        }
    }

    /// <summary>Rejects invalid player snapshots and stalled playback.</summary>
    private bool Healthy(JsonNode? response)
    {
        if (response is not JsonArray players)
        {
            return false;
        }

        try
        {
            return players.All(player => player is JsonObject && player[LavalinkPlayerFields.GuildId] is not null) && !Stalled(players);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or OverflowException)
        {
            return false;
        }
    }

    /// <summary>Tracks progress of connected players and forgets inactive guilds.</summary>
    private bool Stalled(JsonArray players)
    {
        var seen = new HashSet<string>();
        var stalled = false;

        foreach (var player in players)
        {
            if (player?[LavalinkPlayerFields.GuildId]?.ToString() is not { } guild
                || player[LavalinkPlayerFields.Paused]?.GetValue<bool>() != false
                || player[LavalinkPlayerFields.State]?[LavalinkPlayerFields.Connected]?.GetValue<bool>() != true
                || player[LavalinkPlayerFields.Track]?[TrackInfoField]?[StreamField]?.GetValue<bool>() != false
                || player[LavalinkPlayerFields.Track]?[LavalinkPlayerFields.Encoded]?.ToString() is not { } track
                || player[LavalinkPlayerFields.State]?[LavalinkPlayerFields.Position]?.GetValue<long>() is not { } position)
            {
                continue;
            }

            seen.Add(guild);

            if (!_positions.TryGetValue(guild, out var previous)
                || previous.Track != track
                || previous.Position != position)
            {
                _positions[guild] = (track, position, time.GetTimestamp());
            }
            else if (time.GetElapsedTime(previous.Since) >= PlaybackStallTimeout)
            {
                stalled = true;
            }
        }

        foreach (var guild in _positions.Keys.Except(seen).ToArray())
        {
            _positions.Remove(guild);
        }

        return stalled;
    }
}
