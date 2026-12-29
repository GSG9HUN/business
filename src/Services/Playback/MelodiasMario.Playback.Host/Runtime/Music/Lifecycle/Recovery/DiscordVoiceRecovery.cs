using System.Collections.Concurrent;
using System.Diagnostics;
using DSharpPlus.Entities;
using DSharpPlus.Exceptions;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Pairs only in-flight bot voice events. No token survives in a shared credential cache.</summary>
public sealed class DiscordVoiceRecovery(GatewaySessions gateway, ILogger<DiscordVoiceRecovery> logger)
{
    private readonly ConcurrentDictionary<ulong, Pending> _pending = new();
    private static readonly TimeSpan RestDeadline = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan EventDeadline = TimeSpan.FromSeconds(6);

    internal Task<VoiceObservation> ResolveAsync(DiscordGuild guild, ulong botId, VoiceObservation cached,
        ulong target, CancellationToken ct, bool force = false) =>
        ResolveAsync(guild.Id, cached, target, async token =>
        {
            var state = await guild.GetCurrentUserVoiceStateAsync(skipCache: true).WaitAsync(token);
            if (state is null || state.UserId != botId || (state.GuildId.HasValue && state.GuildId != guild.Id))
            {
                return new VoiceObservation(null, null);
            }

            return new VoiceObservation(state.ChannelId ?? 0, state.SessionId);
        }, ct, force);

    internal async Task<VoiceObservation> ResolveAsync(ulong guildId, VoiceObservation cached, ulong target,
        Func<CancellationToken, Task<VoiceObservation>> read, CancellationToken ct, bool force = false)
    {
        if (!force && (cached.Complete || (cached.ChannelId is > 0 && cached.ChannelId != target)))
        {
            return cached;
        }

        var started = Stopwatch.GetTimestamp();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(RestDeadline);
        VoiceObservation result;
        string reason;
        try
        {
            result = await read(limit.Token).WaitAsync(limit.Token);
            reason = result.ChannelId switch
            {
                null => "Unknown",
                0 => "Absent",
                _ when result.ChannelId != target => "DifferentChannel",
                _ => result.Complete ? "Confirmed" : "Incomplete"
            };
        }
        catch (NotFoundException)
        {
            result = new(0, null);
            reason = "NotFound";
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is DiscordException or HttpRequestException or OperationCanceledException)
        {
            result = new(null, null);
            reason = ex.GetType().Name;
        }

        ct.ThrowIfCancellationRequested();
        logger.LogInformation("Discord voice REST. Guild={GuildId} Target={Target} Outcome={Outcome} DurationMs={DurationMs}",
            guildId, target, reason, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return result;
    }

    internal async Task<RecoveryVoice?> RequestAsync(ulong guildId, ulong botId, RecoveryScope scope,
        Func<CancellationToken, Task> send, CancellationToken ct)
    {
        var request = new Pending(botId, scope);
        if (scope.Gateway != gateway.Epoch || !_pending.TryAdd(guildId, request))
        {
            logger.LogInformation("Discord voice refresh skipped. Guild={GuildId} Reason={Reason}",
                guildId, scope.Gateway != gateway.Epoch ? "GatewayChanged" : "AlreadyPending");
            return null;
        }

        var started = Stopwatch.GetTimestamp();
        var outcome = "cancelled";
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limit.CancelAfter(EventDeadline);
            limit.Token.ThrowIfCancellationRequested();
            await send(limit.Token);
            var pair = await request.Completion.Task.WaitAsync(limit.Token);
            ct.ThrowIfCancellationRequested();
            if (scope.Gateway != gateway.Epoch || pair is null)
            {
                outcome = "superseded";
                return null;
            }

            outcome = "received";
            return pair;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            outcome = "timeout";
            return null;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or DiscordException)
        {
            outcome = "failed";
            return null;
        }
        finally
        {
            _pending.TryRemove(new KeyValuePair<ulong, Pending>(guildId, request));
            RecoveryMetrics.Record("voice_credentials", outcome, started);
            logger.LogInformation("Discord voice refresh. Guild={GuildId} Generation={Generation} " +
                "Outcome={Outcome} StateReceived={StateReceived} ServerReceived={ServerReceived} DurationMs={DurationMs}",
                guildId, scope.Generation, outcome, request.StateReceived, request.ServerReceived,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }

    internal void OnState(ulong guildId, ulong userId, ulong? channelId, string? sessionId)
    {
        if (_pending.TryGetValue(guildId, out var request))
        {
            request.State(gateway.Epoch, userId, channelId, sessionId);
        }
    }

    internal void OnServer(ulong guildId, string? endpoint, string? token)
    {
        if (_pending.TryGetValue(guildId, out var request))
        {
            request.Server(gateway.Epoch, endpoint, token);
        }
    }

    private sealed class Pending(ulong botId, RecoveryScope scope)
    {
        private readonly object _sync = new();
        private string? _session;
        private string? _endpoint;
        private string? _token;

        internal TaskCompletionSource<RecoveryVoice?> Completion
        {
            get;
        } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool StateReceived => _session is not null;
        internal bool ServerReceived => _endpoint is not null;

        internal void State(long epoch, ulong userId, ulong? channelId, string? session)
        {
            if (userId != botId)
            {
                return;
            }

            lock (_sync)
            {
                if (epoch != scope.Gateway || channelId != scope.Channel || string.IsNullOrWhiteSpace(session) ||
                    (_session is not null && _session != session))
                {
                    Completion.TrySetResult(null);
                    return;
                }

                _session = session;
                TryComplete();
            }
        }

        internal void Server(long epoch, string? endpoint, string? token)
        {
            lock (_sync)
            {
                if (epoch != scope.Gateway)
                {
                    Completion.TrySetResult(null);
                    return;
                }

                if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(token))
                {
                    _endpoint = null;
                    _token = null;
                    return;
                }

                _endpoint = endpoint;
                _token = token;
                TryComplete();
            }
        }

        private void TryComplete()
        {
            if (_session is not null && _endpoint is not null && _token is not null)
            {
                Completion.TrySetResult(new RecoveryVoice(_session, _endpoint, _token));
            }
        }
    }
}
