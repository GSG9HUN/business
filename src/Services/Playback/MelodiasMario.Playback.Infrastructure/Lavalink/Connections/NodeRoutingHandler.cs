using System.Net;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections.Constants;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Routes Lavalink SDK requests to the currently selected node.
/// </summary>
public sealed class NodeRoutingHandler(LavalinkRoutes routes) : DelegatingHandler
{
    private const string WebSocketPath = "/v4/websocket";

    /// <summary>Routes a request to the active node and reports player command failures.</summary>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.PathAndQuery;

        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid Lavalink request path.");
        }

        NodeSession? expected = null;
        Uri origin;

        if (path == WebSocketPath)
        {
            origin = routes.Select(request);
        }
        else
        {
            var current = routes.Current;

            if (current is null || !routes.Online)
            {
                throw new HttpRequestException("Lavalink unavailable.");
            }

            routes.Check(current);

            expected = current;
            origin = current.Origin;

            path = ResolvePlayerPath(path, current.Id);
        }

        request.Headers.Host = null;
        request.RequestUri = new Uri(origin, path);

        var command = expected is not null
            && request.Method == HttpMethod.Patch
            && path.Contains(LavalinkProtocol.PlayersPath + "/", StringComparison.Ordinal);
        using var commandDeadline = command ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : null;
        commandDeadline?.CancelAfter(LavalinkProtocol.CommandTimeout);
        HttpResponseMessage response;
        try
        {
            response = await base.SendAsync(request, commandDeadline?.Token ?? cancellationToken);
        }
        catch (Exception ex) when (command && ex is HttpRequestException or OperationCanceledException)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                routes.ReportCommand(expected!, false);
            }
            throw;
        }

        if (command
            && (response.IsSuccessStatusCode || response.StatusCode >= HttpStatusCode.InternalServerError))
        {
            routes.ReportCommand(expected!, response.IsSuccessStatusCode);
        }

        try
        {
            if (expected is not null)
            {
                routes.Check(expected);
            }

            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>Replaces the session segment while preserving the player resource and query.</summary>
    private static string ResolvePlayerPath(string path, string sessionId)
    {
        if (!path.StartsWith(LavalinkProtocol.SessionPath, StringComparison.Ordinal))
        {
            return path;
        }

        var end = path.IndexOf('/', LavalinkProtocol.SessionPath.Length);

        if (end < 0 || !path.AsSpan(end).StartsWith(LavalinkProtocol.PlayersPath, StringComparison.Ordinal))
        {
            return path;
        }

        return LavalinkProtocol.SessionPath + Uri.EscapeDataString(sessionId) + path[end..];
    }
}
