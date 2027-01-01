using System.Net.Http.Json;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.Json;
using Lavalink4NET;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections.Constants;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

/// <summary>Implements session-bound REST inspection and non-replacing repairs without retrying commands.</summary>
internal sealed class LavalinkRecoveryClient(
    LavalinkRoutes routes,
    IHttpClientFactory clients,
    IOptions<AudioServiceOptions> options
)
{
    private const string RecoveryClient = "PlaybackRecovery";
    private const string AuthorizationHeader = "Authorization";
    private const string InfoPath = "/v4/info";
    private const string NoReplace = "?noReplace=true";
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(3);

    /// <summary>Queries the current session for the node health monitor.</summary>
    internal Task<JsonNode?> ReadPlayersAsync(NodeSession node, CancellationToken cancellationToken) =>
        ReadAsync(PlayersUrl(node), cancellationToken);

    /// <summary>Queries the candidate node before switching routes.</summary>
    internal Task<JsonNode?> ReadInfoAsync(Uri origin, CancellationToken cancellationToken) =>
        ReadAsync(new Uri(origin, InfoPath), cancellationToken);

    /// <summary>Builds the endpoint for one specific Lavalink session.</summary>
    private static Uri PlayersUrl(NodeSession node) =>
        new(node.Origin, $"{LavalinkProtocol.SessionPath}{Uri.EscapeDataString(node.Id)}{LavalinkProtocol.PlayersPath}");

    /// <summary>Confirms a missing player against the session list. An inconclusive lookup remains unknown.</summary>
    internal async Task<(bool Missing, JsonObject? State)> ReadPlayerAsync(
        ulong guildId,
        NodeSession node,
        CancellationToken cancellationToken
    )
    {
        using var http = CreateClient();
        var playersUrl = PlayersUrl(node);
        using var response = await http.GetAsync($"{playersUrl}/{guildId}", cancellationToken);
        routes.Check(node);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            var missing = await ConfirmMissingAsync(http, playersUrl, guildId, cancellationToken);
            routes.Check(node);
            return (missing, null);
        }

        response.EnsureSuccessStatusCode();
        var state = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken);
        routes.Check(node);

        if (state?[LavalinkPlayerFields.GuildId]?.ToString() != guildId.ToString())
        {
            throw new InvalidDataException("Unexpected Lavalink guild.");
        }

        return (false, state);
    }

    /// <summary>Returns false for a rejected repair. The caller validates its reservation before interpreting the reply.</summary>
    internal async Task<bool> RepairAsync(
        NodeSession node,
        ulong guildId,
        JsonObject body,
        Action ensureCurrent,
        CancellationToken cancellationToken
    )
    {
        using var http = CreateClient();
        var playerUrl = new Uri($"{PlayersUrl(node)}/{guildId}");
        using var response = await PatchPlayerAsync(http, node, playerUrl, body, cancellationToken);
        ensureCurrent();

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        return true;
    }

    /// <summary>Counts transport failures only when the caller did not cancel the operation.</summary>
    private async Task<HttpResponseMessage> PatchPlayerAsync(
        HttpClient http,
        NodeSession node,
        Uri playerUrl,
        JsonObject body,
        CancellationToken cancellationToken
    )
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(LavalinkProtocol.CommandTimeout);

        try
        {
            var response = await http.PatchAsJsonAsync($"{playerUrl}{NoReplace}", body, deadline.Token);

            if (response.IsSuccessStatusCode
                || response.StatusCode >= HttpStatusCode.InternalServerError)
            {
                routes.ReportCommand(node, response.IsSuccessStatusCode);
            }

            return response;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is HttpRequestException or OperationCanceledException)
        {
            routes.ReportCommand(node, false);
            throw;
        }
    }

    /// <summary>Uses the named client so recovery never shares the SDK's routing handler.</summary>
    private HttpClient CreateClient()
    {
        var client = clients.CreateClient(RecoveryClient);

        client.DefaultRequestHeaders.TryAddWithoutValidation(AuthorizationHeader, options.Value.Passphrase);

        return client;
    }

    /// <summary>Only a valid player list that excludes the guild confirms absence.</summary>
    private static async Task<bool> ConfirmMissingAsync(
        HttpClient http,
        Uri playersUrl,
        ulong guildId,
        CancellationToken cancellationToken
    )
    {
        var players = await http.GetFromJsonAsync<JsonArray>(playersUrl, cancellationToken)
            ?? throw new InvalidDataException("Missing Lavalink players response.");

        return players.All(player => ulong.TryParse(player?[LavalinkPlayerFields.GuildId]?.ToString(), out var id)
            && id != 0 && id != guildId);
    }

    /// <summary>Treats failed health reads as missing evidence and propagates caller cancellation.</summary>
    private async Task<JsonNode?> ReadAsync(Uri url, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ProbeTimeout);
        using var client = CreateClient();

        try
        {
            return await client.GetFromJsonAsync<JsonNode>(url, timeout.Token);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested
            && ex is HttpRequestException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }
}
