namespace MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

/// <summary>
/// Coordinates the active Lavalink endpoint and session identity
/// for the single playback transport.
/// </summary>
public sealed class LavalinkRoutes(Uri primary, Uri? secondary)
{
    private const int AttemptsBeforeFailover = 2;
    private readonly Uri _primary = primary;
    private readonly AsyncLocal<NodeSession?> _expected = new();

    private volatile NodeSession? _active;
    private volatile Uri _candidate = primary;
    private volatile bool _online;

    private int _failures;

    public NodeSession? Former { get; private set; }

    public NodeSession? Current => _active;

    public NodeSession? RequestNode => _expected.Value ?? Current;

    public bool Online => _online;

    public bool Known(string origin) => origin == _primary.GetLeftPart(UriPartial.Authority) || origin == secondary?.GetLeftPart(UriPartial.Authority);

    public void Offline()
    {
        _online = false;
    }

    public void Ready(string id)
    {
        if (_active is { } previous && (previous.Origin != _candidate || previous.Id != id))
        {
            Former = previous;
        }

        _active = new NodeSession(_candidate, id);

        _failures = 0;
        _online = true;
    }

    public Uri Select(HttpRequestMessage request)
    {
        Offline();

        if (_failures >= AttemptsBeforeFailover && secondary is not null)
        {
            _candidate = _candidate == _primary
                ? secondary
                : _primary;

            _failures = 0;
        }

        _failures++;

        request.Headers.Remove("Session-Id");

        if (_active is { } previous && previous.Origin == _candidate)
        {
            request.Headers.Add("Session-Id", previous.Id);
        }

        return _candidate;
    }

    public void Check(NodeSession current)
    {
        if (!_online || !ReferenceEquals(current, Current) || (_expected.Value is { } expected && !ReferenceEquals(expected, current)))
        {
            throw new HttpRequestException("Lavalink session changed.");
        }
    }

    public async Task PinnedAsync(NodeSession? expected, Func<Task> send)
    {
        var previous = _expected.Value;

        try
        {
            _expected.Value = expected;

            if (expected is not null)
            {
                Check(expected);
            }

            await send();
            if (expected is not null)
            {
                Check(expected);
            }
        }
        finally
        {
            _expected.Value = previous;
        }
    }
}
