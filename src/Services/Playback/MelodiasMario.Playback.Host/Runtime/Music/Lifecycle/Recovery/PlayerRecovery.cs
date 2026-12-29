using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Inspects and restores a Lavalink player while retaining
/// the current guild playback generation.
/// </summary>
public sealed class PlayerRecovery(
    LavalinkRoutes routes,
    GuildPlaybackSessions sessions,
    IQueueRepository queue,
    IHttpClientFactory clients,
    IOptions<AudioServiceOptions> options)
{
    internal Func<ILavalinkPlayer, RecoveryVoice?> ReadVoice { get; init; } = RecoveryVoice.Read;

    public bool Online => routes.Online;
    internal long ConnectionNumber => routes.ConnectionNumber;

    internal async Task<RecoveryDecision> CheckAsync(ulong guildId, PlaybackSession? session,
        RecoveryScope scope, PlayerRecoveryWindow window, VoiceObservation discord, bool registered,
        CancellationToken cancellationToken, Action<Guid>? idle = null, Action? restoring = null,
        Func<bool>? stillCurrent = null, RecoveryVoice? fresh = null)
    {
        if (routes.Current is not { } node || !Online || scope.Connection != ConnectionNumber)
        {
            window.Reset();
            return new(Repair.Waiting, "NodeUnavailable", default);
        }

        void CheckRoute()
        {
            routes.Check(node);
            cancellationToken.ThrowIfCancellationRequested();
            if (stillCurrent?.Invoke() == false)
            {
                throw new PlaybackSessionExpiredException();
            }
        }

        try
        {
            if (session is null)
            {
                CheckRoute();
                var (remote, state) = await ReadAsync(guildId, node, cancellationToken);
                CheckRoute();
                return window.Evaluate(scope, discord.Compare(scope.Channel, registered, null, null, null, remote, state));
            }

            var reservation = await sessions.ReserveControlAsync(session, "RepairPlayer", cancellationToken);
            try
            {
                return await sessions.RunTransportAsync(session, async () =>
                {
                    void EnsureCurrent()
                    {
                        CheckRoute();
                        sessions.ValidateControl(session, reservation);
                    }

                    EnsureCurrent();
                    var result = await InspectAsync(session, scope, window, discord, registered, node,
                        EnsureCurrent, cancellationToken, idle, restoring, fresh);
                    EnsureCurrent();
                    return result;
                });
            }
            finally
            {
                sessions.ReleaseControl(reservation);
            }
        }
        catch
        {
            window.Reset();
            throw;
        }
    }

    private async Task<RecoveryDecision> InspectAsync(PlaybackSession session, RecoveryScope scope,
        PlayerRecoveryWindow window, VoiceObservation discord, bool registered, NodeSession node,
        Action ensureCurrent, CancellationToken cancellationToken, Action<Guid>? idle, Action? restoring, RecoveryVoice? fresh)
    {
        var player = session.Player;
        var expectedAttempt = sessions.GetReadyAttemptId(session);
        var (remote, state) = await ReadAsync(session.GuildId, node, cancellationToken);
        ensureCurrent();

        var sdkVoice = ReadVoice(player);
        var credentials = fresh ?? sdkVoice;
        var evidence = discord.Compare(scope.Channel, registered, player.ConnectionState.IsConnected,
            player.VoiceChannelId, credentials, remote, state);
        var decision = window.Evaluate(scope, evidence);

        if (decision.Action == Repair.Healthy)
        {
            if (!player.ConnectionState.IsConnected)
            {
                await player.RefreshAsync(cancellationToken);
                ensureCurrent();
                if (!player.ConnectionState.IsConnected)
                {
                    return new(Repair.Waiting, "SdkRefreshPending", evidence);
                }

                decision = new(Repair.Healthy, "SdkRefreshed", evidence with
                {
                    SdkConnected = true
                });
            }

            if (expectedAttempt is { } attempt && idle is not null &&
                state!.ContainsKey("track") && state["track"] is null && sessions.GetReadyAttemptId(session) == attempt)
            {
                idle(attempt);
                return new(Repair.Waiting, "ReconcilingIdleTrack", evidence);
            }

            return decision;
        }

        if (decision.Action != Repair.Restore)
        {
            return decision;
        }

        var body = CreateVoicePayload(credentials!, scope.Channel);
        if (remote == RemotePlayerState.Missing)
        {
            if (sessions.HasPendingFilterChange(session))
            {
                return new(Repair.Waiting, "PendingFilterChange", evidence);
            }

            var pending = await queue.GetPendingStartsAsync(session.GuildId, cancellationToken);
            ensureCurrent();
            if (pending.Count != 0)
            {
                return new(Repair.Waiting, "PendingStart", evidence);
            }

            if (!AddPlaybackState(session, player, body))
            {
                window.RecordRepair("PlaybackStateUnavailable");
                return new(Repair.Waiting, "PlaybackStateUnavailable", evidence);
            }
        }

        ensureCurrent();
        var latest = ReadVoice(player);
        if (sessions.GetReadyAttemptId(session) != expectedAttempt || player.VoiceChannelId != scope.Channel ||
            (!SameVoice(latest, sdkVoice) && !SameVoice(latest, credentials)))
        {
            window.Reset();
            return new(Repair.Waiting, "PlayerChangedDuringRepair", evidence);
        }

        restoring?.Invoke();
        using var http = CreateClient();
        var playerUrl = new Uri($"{PlayersUrl(node)}/{session.GuildId}");
        using var update = await PatchPlayerAsync(http, node, playerUrl, body, cancellationToken);
        ensureCurrent();

        var rejected = update.StatusCode == HttpStatusCode.BadRequest;
        if (!rejected)
        {
            update.EnsureSuccessStatusCode();
        }

        var reason = rejected ? "VoiceRepairRejected" : "VoiceRepairSent";
        window.RecordRepair(reason);
        return new(Repair.Waiting, reason, evidence);
    }

    private static bool SameVoice(RecoveryVoice? left, RecoveryVoice? right) =>
        left?.SessionId == right?.SessionId && left?.Endpoint == right?.Endpoint && left?.Token == right?.Token;

    private static Uri PlayersUrl(NodeSession node) =>
        new(node.Origin, $"/v4/sessions/{Uri.EscapeDataString(node.Id)}/players");

    internal async Task<VoiceEvidence> ConfirmAsync(ulong guildId, RecoveryScope scope, VoiceObservation discord,
        ILavalinkPlayer? player, bool registered, CancellationToken cancellationToken)
    {
        if (routes.Current is not { } node || !Online || scope.Connection != ConnectionNumber)
        {
            return default;
        }

        var (remote, state) = await ReadAsync(guildId, node, cancellationToken);
        return discord.Compare(scope.Channel, registered, player?.ConnectionState.IsConnected, player?.VoiceChannelId,
            player is null ? null : ReadVoice(player), remote, state);
    }

    internal async Task<RemotePlayerState> ProbeAsync(ulong guildId, CancellationToken cancellationToken)
    {
        if (routes.Current is not { } node || !Online)
        {
            return RemotePlayerState.Unknown;
        }

        var (remote, _) = await ReadAsync(guildId, node, cancellationToken);
        return remote;
    }

    private async Task<(RemotePlayerState Remote, JsonObject? State)> ReadAsync(
        ulong guildId, NodeSession node, CancellationToken cancellationToken)
    {
        using var http = CreateClient();
        var playersUrl = PlayersUrl(node);
        using var response = await http.GetAsync($"{playersUrl}/{guildId}", cancellationToken);
        routes.Check(node);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            var missing = await ConfirmMissingAsync(http, playersUrl, guildId, cancellationToken);
            routes.Check(node);
            return (missing ? RemotePlayerState.Missing : RemotePlayerState.Unknown, null);
        }

        response.EnsureSuccessStatusCode();
        var state = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken);
        routes.Check(node);
        if (state?["guildId"]?.ToString() != guildId.ToString())
        {
            throw new InvalidDataException("Unexpected Lavalink guild.");
        }

        var status = state["state"]?["connected"]?.GetValue<bool>() switch
        {
            true => RemotePlayerState.Connected,
            false => RemotePlayerState.Disconnected,
            null => RemotePlayerState.Unknown
        };
        return (status, state);
    }

    private async Task<HttpResponseMessage> PatchPlayerAsync(HttpClient http, NodeSession node, Uri playerUrl, JsonObject body, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            var response = await http.PatchAsJsonAsync($"{playerUrl}?noReplace=true", body, deadline.Token);

            if (response.IsSuccessStatusCode || (int)response.StatusCode >= 500)
            {
                routes.ReportCommand(node, response.IsSuccessStatusCode);
            }
            return response;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is HttpRequestException or OperationCanceledException)
        {
            routes.ReportCommand(node, false);
            throw;
        }
    }

    private HttpClient CreateClient()
    {
        var client = clients.CreateClient("PlaybackRecovery");

        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", options.Value.Passphrase);

        return client;
    }

    private static async Task<bool> ConfirmMissingAsync(HttpClient http, Uri playersUrl, ulong guildId, CancellationToken cancellationToken)
    {
        var players = await http.GetFromJsonAsync<JsonArray>(playersUrl, cancellationToken)
            ?? throw new InvalidDataException("Missing Lavalink players response.");

        return players.All(player => ulong.TryParse(player?["guildId"]?.ToString(), out var id)
            && id != 0 && id != guildId);
    }

    private static JsonObject CreateVoicePayload(RecoveryVoice server, ulong channelId)
    {
        return new JsonObject
        {
            ["voice"] = new JsonObject
            {
                ["sessionId"] = server.SessionId,
                ["channelId"] = channelId.ToString(),
                ["token"] = server.Token,
                ["endpoint"] = server.Endpoint
            }
        };
    }

    private bool AddPlaybackState(PlaybackSession session, ILavalinkPlayer player, JsonObject body)
    {
        var item = sessions.GetReadyQueueItemId(session);

        var track = player.CurrentTrack;

        if ((track is not null) != item.HasValue)
        {
            return false;
        }

        if (track is not null)
        {
            body["track"] = new JsonObject
            {
                ["encoded"] = track.ToString()
            };

            body["paused"] = player.State == PlayerState.Paused;

            if (track.IsSeekable && !track.IsLiveStream)
            {
                if (player.Position is not { } position)
                {
                    return false;
                }

                body["position"] = Math.Clamp((long)position.Position.TotalMilliseconds, 0L, Math.Max(0L, (long)track.Duration.TotalMilliseconds - 1));
            }
        }

        var volume = sessions.GetConfirmedVolume(session.GuildId) ?? player.Volume;

        body["volume"] = Math.Clamp((int)Math.Round(volume * 100), 0, 1000);

        var filters = sessions.GetConfirmedFilters(session.GuildId);

        if (filters is not null)
        {
            body["filters"] = JsonSerializer.SerializeToNode(LavalinkFilterMapper.ToWire(filters));
        }

        return true;
    }
}
