using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using DSharpPlus.Net.Gateway;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Compatibility boundary for DSharpPlus 5.0.0-nightly-02574. Its opcode 7 handler identifies.
/// A locally initiated resumable close enters the SDK's own resume and invalid-session paths.
/// Each gateway client owns its transport. Tokens, dispatch sequences and session IDs stay in the SDK.
/// </summary>
internal sealed class GatewayResumeTransport(ITransportService inner, ILogger<GatewayResumeTransport> logger)
    : ITransportService
{
    private const int ResumableClose = 4000;
    private string? _query;
    private int? _shard;
    private bool _ready;
    private bool _resumeClose;
    private long? _started;

    public ValueTask ConnectAsync(string url, int? shardId)
    {
        _shard = shardId;
        // The READY resume URL omits the version, encoding and compression negotiated at startup.
        var address = new Uri(url);
        _query ??= address.Query;
        if (address.Query.Length == 0 && _query.Length != 0)
        {
            url = new UriBuilder(address) { Query = _query }.Uri.AbsoluteUri;
        }

        return inner.ConnectAsync(url, shardId);
    }

    public ValueTask WriteAsync(byte[] payload) => inner.WriteAsync(payload);

    public ValueTask DisconnectAsync(WebSocketCloseStatus closeStatus)
    {
        if (_resumeClose)
        {
            _resumeClose = false;
            // NormalClosure would invalidate the very session we are trying to resume.
            if (closeStatus == WebSocketCloseStatus.NormalClosure)
            {
                closeStatus = (WebSocketCloseStatus)ResumableClose;
            }
        }

        return inner.DisconnectAsync(closeStatus);
    }

    public async ValueTask<TransportFrame> ReadAsync()
    {
        var frame = await inner.ReadAsync();
        var signal = Inspect(frame);
        switch (signal)
        {
            case Signal.Reconnect:
                _started ??= Stopwatch.GetTimestamp();
                logger.LogInformation("Received RECONNECT. Shard={Shard} AttemptResume={AttemptResume}", _shard, _ready);
                if (_ready)
                {
                    _ready = false;
                    _resumeClose = true;
                    // Local close notification, never sent as a Discord gateway payload.
                    return new TransportFrame(ResumableClose);
                }
                break;

            case Signal.Invalid:
                _ready = false;
                break;

            case Signal.Ready:
            case Signal.Resumed:
                _ready = true;
                if (_started is { } started)
                {
                    var outcome = signal == Signal.Resumed ? "resumed" : "identified";
                    _started = null;
                    RecoveryMetrics.Record("gateway_reconnect", outcome, started);
                    logger.LogInformation("Gateway reconnect completed. Shard={Shard} Outcome={Outcome} DurationMs={DurationMs}",
                        _shard, outcome, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
                }
                break;
        }

        return frame;
    }

    private enum Signal
    {
        Other,
        Ready,
        Resumed,
        Reconnect,
        Invalid
    }

    private static Signal Inspect(TransportFrame frame)
    {
        try
        {
            if (frame.TryGetMessage(out var text))
            {
                if (text.Length > 256 && !text.Contains("READY", StringComparison.Ordinal) &&
                    !text.Contains("RESUMED", StringComparison.Ordinal))
                {
                    return Signal.Other;
                }

                return Inspect(Encoding.UTF8.GetBytes(text));
            }

            if (frame.TryGetStreamMessage(out var stream))
            {
                return Inspect(stream.TryGetBuffer(out var buffer) ? buffer.AsSpan() : stream.ToArray());
            }
        }
        catch (JsonException)
        {
            // Preserve the SDK's handling of invalid input.
        }

        return Signal.Other;
    }

    private static Signal Inspect(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return Signal.Other;
        }

        var opcode = -1;
        var dispatch = Signal.Other;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var op = reader.ValueTextEquals("op"u8);
            var name = reader.ValueTextEquals("t"u8);
            if (!reader.Read())
            {
                return Signal.Other;
            }

            if (op && reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out opcode))
            {
                if (opcode == 7)
                {
                    return Signal.Reconnect;
                }

                if (opcode == 9)
                {
                    return Signal.Invalid;
                }

                if (opcode != 0)
                {
                    return Signal.Other;
                }
            }
            else if (name && reader.TokenType == JsonTokenType.String)
            {
                dispatch = reader.ValueTextEquals("RESUMED"u8) ? Signal.Resumed :
                    reader.ValueTextEquals("READY"u8) ? Signal.Ready : Signal.Other;
                if (opcode == 0)
                {
                    return dispatch;
                }
            }

            reader.Skip();
        }

        return opcode == 0 ? dispatch : Signal.Other;
    }

    public void Dispose()
    {
        if (_started is { } started)
        {
            RecoveryMetrics.Record("gateway_reconnect", "aborted", started);
            _started = null;
        }
        // The pinned SDK initializes its socket on the first ConnectAsync call.
        if (_query is not null)
        {
            inner.Dispose();
        }
    }
}
