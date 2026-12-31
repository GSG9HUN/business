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

    private readonly object _sync = new();
    private long _connectionNumber;
    public long ConnectionNumber => Interlocked.Read(ref _connectionNumber);
    private long _outage;
    public long OutageStarted => Interlocked.Read(ref _outage);
    private int _commandFailures;
    private TaskCompletionSource _switch = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int CommandFailures => Volatile.Read(ref _commandFailures);
    public Task SwitchRequested => _switch.Task;
    public Uri? Other => _candidate == _primary ? secondary : _primary;

    public void ReportCommand(NodeSession expected, bool succeeded)
    {
        lock (_sync)
        {
            if (!ReferenceEquals(expected, Current) || !_online)
            {
                return;
            }
            _commandFailures = succeeded ? 0 : _commandFailures + 1;
        }
    }

    public bool Switch(NodeSession expected)
    {
        lock (_sync)
        {
            if (!ReferenceEquals(expected, Current) || !_online || Other is not { } target)
            {
                return false;
            }

            Offline();
            _candidate = target;
            _failures = 0;
            _switch.TrySetResult();
            return true;
        }
    }

    public Uri Candidate => _candidate;

    public NodeSession? Current => _active;

    public NodeSession? RequestNode => _expected.Value ?? Current;

    public bool Online => _online;

    public bool Known(string origin) => origin == _primary.GetLeftPart(UriPartial.Authority) || origin == secondary?.GetLeftPart(UriPartial.Authority);

    public void Offline(NodeSession? expected = null)
    {
        lock (_sync)
        {
            if (expected is not null && !ReferenceEquals(expected, Current))
            {
                return;
            }

            if (_online)
            {
                Interlocked.Exchange(ref _outage, System.Diagnostics.Stopwatch.GetTimestamp());
            }

            _online = false;
        }
    }

    public void Ready(string id)
    {
        lock (_sync)
        {
            Interlocked.Increment(ref _connectionNumber);
            _active = new NodeSession(_candidate, id);
            _switch = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _commandFailures = 0;
            _failures = 0;
            Interlocked.Exchange(ref _outage, 0);
            _online = true;
        }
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
