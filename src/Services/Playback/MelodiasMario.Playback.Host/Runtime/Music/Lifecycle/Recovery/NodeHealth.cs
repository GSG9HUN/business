using System.Text.Json;
using System.Text.Json.Nodes;
using Lavalink4NET;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>One monitor per physical SDK connection. Never retransmit failed player commands.</summary>
public sealed class NodeHealth(LavalinkRoutes routes, IHttpClientFactory clients,
    IOptions<AudioServiceOptions> options, TimeProvider time, ILogger<NodeHealth> logger)
{
    private readonly Dictionary<string, (string Track, long Position, long Since)> _positions = new();
    private NodeSession? _observed;
    private int _failures;

    public async Task RunAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10), time);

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

    internal async Task InspectAsync(CancellationToken ct)
    {
        if (routes.Current is not { } current || !routes.Online || routes.Other is not { } other)
        {
            return;
        }

        if (!ReferenceEquals(current, _observed))
        {
            _positions.Clear();
            _observed = current;
            _failures = 0;
        }

        var path = $"/v4/sessions/{Uri.EscapeDataString(current.Id)}/players";
        var data = await ReadAsync(new Uri(current.Origin, path), ct);

        if (!ReferenceEquals(current, routes.Current) || !routes.Online)
        {
            return;
        }

        var failed = !Healthy(data);
        _failures = failed ? _failures + 1 : 0;

        if (_failures < 3 && routes.CommandFailures < 3)
        {
            return;
        }

        var info = await ReadAsync(new Uri(other, "/v4/info"), ct);

        if (info?["version"]?["major"]?.GetValue<int>() == 4 && routes.Switch(current))
        {
            logger.LogWarning("Lavalink health checks failed. Switching to {Host} under the ownership fence.", other.Host);
        }
    }

    private bool Healthy(JsonNode? response)
    {
        if (response is not JsonArray players)
        {
            return false;
        }

        try
        {
            return players.All(player => player is JsonObject && player["guildId"] is not null) && !Stalled(players);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or OverflowException)
        {
            return false;
        }
    }

    private bool Stalled(JsonArray players)
    {
        var seen = new HashSet<string>();
        var stalled = false;

        foreach (var player in players)
        {
            if (player?["guildId"]?.ToString() is not { } guild ||
                player["paused"]?.GetValue<bool>() != false ||
                player["state"]?["connected"]?.GetValue<bool>() != true ||
                player["track"]?["info"]?["isStream"]?.GetValue<bool>() != false ||
                player["track"]?["encoded"]?.ToString() is not { } track ||
                player["state"]?["position"]?.GetValue<long>() is not { } position)
            {
                continue;
            }

            seen.Add(guild);

            if (!_positions.TryGetValue(guild, out var previous) || previous.Track != track || previous.Position != position)
            {
                _positions[guild] = (track, position, time.GetTimestamp());
            }
            else if (time.GetElapsedTime(previous.Since) >= TimeSpan.FromSeconds(30))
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

    private async Task<JsonNode?> ReadAsync(Uri url, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        using var client = clients.CreateClient("PlaybackRecovery");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", options.Value.Passphrase);

        try
        {
            return await client.GetFromJsonAsync<JsonNode>(url, timeout.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }
}
