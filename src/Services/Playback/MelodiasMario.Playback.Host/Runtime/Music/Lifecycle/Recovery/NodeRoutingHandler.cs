using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Routes Lavalink SDK requests to the currently selected node.
/// </summary>
public sealed class NodeRoutingHandler(LavalinkRoutes routes) : DelegatingHandler
{
    private const string WebSocketPath = "/v4/websocket";
    private const string SessionPrefix = "/v4/sessions/";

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

        var command = expected is not null && request.Method == HttpMethod.Patch &&
            path.Contains("/players/", StringComparison.Ordinal);
        using var commandDeadline = command ? CancellationTokenSource.CreateLinkedTokenSource(cancellationToken) : null;
        commandDeadline?.CancelAfter(TimeSpan.FromSeconds(5));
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

        if (command && (response.IsSuccessStatusCode || (int)response.StatusCode >= 500))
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
