using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Routes Lavalink SDK requests to the currently selected node.
/// </summary>
public sealed class NodeRoutingHandler(LavalinkRoutes routes) : DelegatingHandler
{
    private const string WebSocketPath = "/v4/websocket";
    private const string SessionPrefix = "/v4/sessions/";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.PathAndQuery;

        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid Lavalink request path.");
        }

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

            origin = current.Origin;

            path = ResolvePlayerPath(path, current.Id);
        }

        request.Headers.Host = null;
        request.RequestUri = new Uri(origin, path);

        return base.SendAsync(request, cancellationToken);
    }

    private static string ResolvePlayerPath(string path, string sessionId)
    {
        if (!path.StartsWith(SessionPrefix, StringComparison.Ordinal))
        {
            return path;
        }

        var end = path.IndexOf('/', SessionPrefix.Length);

        if (end < 0 || !path.AsSpan(end).StartsWith("/players", StringComparison.Ordinal))
        {
            return path;
        }

        return SessionPrefix + Uri.EscapeDataString(sessionId) + path[end..];
    }
}
