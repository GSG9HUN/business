using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lavalink4NET;
using Lavalink4NET.Players;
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

    public async Task<Repair> CheckAsync(PlaybackSession session, ulong channelId, bool retry, CancellationToken cancellationToken, Action<Guid>? idle = null, Action? restoring = null)
    {
        if (routes.Current is not { } node || !Online)
        {
            return Repair.Waiting;
        }

        var reservation = await sessions.ReserveControlAsync(session, "RepairPlayer", cancellationToken);

        try
        {
            return await sessions.RunTransportAsync(session,
                async () =>
                {
                    void EnsureCurrent()
                    {
                        routes.Check(node);

                        sessions.ValidateControl(session, reservation);
                    }

                    EnsureCurrent();

                    var player = session.Player;
                    if (player.VoiceChannelId != channelId)
                    {
                        return Repair.Rejoin;
                    }

                    var result = await InspectAsync(session, player, channelId, node, retry, EnsureCurrent, cancellationToken, idle, restoring);
                    EnsureCurrent();
                    return result;
                });
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
    }

    private async Task<Repair> InspectAsync(
        PlaybackSession session,
        ILavalinkPlayer player,
        ulong channelId,
        NodeSession node,
        bool retry,
        Action ensureCurrent,
        CancellationToken cancellationToken, Action<Guid>? idle, Action? restoring)
    {
        using var http = CreateClient();

        var playersUrl = new Uri(node.Origin, $"/v4/sessions/{Uri.EscapeDataString(node.Id)}/players");

        var playerUrl = new Uri($"{playersUrl}/{session.GuildId}");

        var expectedAttempt = sessions.GetReadyAttemptId(session);

        using var response = await http.GetAsync(playerUrl, cancellationToken);

        ensureCurrent();

        var missing = response.StatusCode == HttpStatusCode.NotFound;

        if (missing)
        {
            var confirmedMissing = await ConfirmMissingAsync(http, playersUrl, session.GuildId, cancellationToken);

            if (!confirmedMissing)
            {
                return Repair.Waiting;
            }
        }
        else
        {
            response.EnsureSuccessStatusCode();

            var state = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken)
                ?? throw new InvalidDataException("Missing Lavalink player response.");

            ensureCurrent();

            var result = await InspectExistingAsync(session, player, channelId, state, retry, cancellationToken);

            ensureCurrent();

            if (result == Repair.Healthy && expectedAttempt is { } attempt && idle is not null &&
                state.ContainsKey("track") && state["track"] is null && sessions.GetReadyAttemptId(session) == attempt)
            {
                idle(attempt);
                return Repair.Waiting;
            }

            if (result.HasValue)
            {
                return result.Value;
            }
        }

        if (retry)
        {
            return Repair.Rejoin;
        }

        var body = CreateVoicePayload(player, channelId);

        if (body is null)
        {
            return Repair.Rejoin;
        }

        if (missing)
        {
            if (sessions.HasPendingFilterChange(session))
            {
                return Repair.Waiting;
            }

            var pending = await queue.GetPendingStartsAsync(session.GuildId, cancellationToken);

            if (pending.Count != 0)
            {
                return Repair.Waiting;
            }

            if (!AddPlaybackState(session, player, body))
            {
                return Repair.Rejoin;
            }
        }

        ensureCurrent();

        if (sessions.GetReadyAttemptId(session) != expectedAttempt)
        {
            return Repair.Waiting;
        }

        restoring?.Invoke();
        using var update = await PatchPlayerAsync(http, node, playerUrl, body, cancellationToken);
        ensureCurrent();

        if (update.StatusCode == HttpStatusCode.BadRequest)
        {
            return Repair.Rejoin;
        }

        update.EnsureSuccessStatusCode();

        return Repair.Waiting;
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

        return players.All(player => player?["guildId"]?.ToString() != guildId.ToString());
    }

    private async Task<Repair?> InspectExistingAsync(
        PlaybackSession session,
        ILavalinkPlayer player,
        ulong channelId,
        JsonObject state,
        bool retry,
        CancellationToken cancellationToken)
    {
        if (state["guildId"]?.ToString() != session.GuildId.ToString())
        {
            throw new InvalidDataException("Unexpected Lavalink guild.");
        }

        var connected = state["state"]?["connected"]
            ?.GetValue<bool>() == true;

        if (!connected)
        {
            return retry ? Repair.Rejoin : null;
        }

        var voice = state["voice"];

        var sessionMatches = ReadVoice(player) is { } credentials
            && voice?["sessionId"]?.ToString() == credentials.SessionId;

        var channelMatches = voice?["channelId"] is not { } remoteChannel || remoteChannel.ToString() == channelId.ToString();

        if (!sessionMatches || !channelMatches)
        {
            return Repair.Rejoin;
        }

        if (retry || !player.ConnectionState.IsConnected)
        {
            await player.RefreshAsync(cancellationToken);
        }

        return Repair.Healthy;
    }

    private JsonObject? CreateVoicePayload(ILavalinkPlayer player, ulong channelId)
    {
        if (ReadVoice(player) is not { } server || string.IsNullOrWhiteSpace(server.SessionId)
            || string.IsNullOrWhiteSpace(server.Endpoint) || string.IsNullOrWhiteSpace(server.Token))
        {
            return null;
        }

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
