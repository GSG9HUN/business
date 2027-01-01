using System.Text.Json.Nodes;
using System.Text.Json;
using Lavalink4NET.Players;
using Lavalink4NET;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections.Constants;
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
    private const int VolumePercentScale = 100;
    private const int MaximumVolumePercent = 1000;
    private const string VoiceField = "voice";
    private const string SessionIdField = "sessionId";
    private const string ChannelIdField = "channelId";
    private const string TokenField = "token";
    private const string EndpointField = "endpoint";
    private const string VolumeField = "volume";
    private const string FiltersField = "filters";
    private const string NodeUnavailableReason = "NodeUnavailable";
    private const string RepairPlayerOperation = "RepairPlayer";
    private const string SdkRefreshPendingReason = "SdkRefreshPending";
    private const string SdkRefreshedReason = "SdkRefreshed";
    private const string ReconcilingIdleTrackReason = "ReconcilingIdleTrack";
    private const string PendingFilterChangeReason = "PendingFilterChange";
    private const string PendingStartReason = "PendingStart";
    private const string PlaybackStateUnavailableReason = "PlaybackStateUnavailable";
    private const string PlayerChangedDuringRepairReason = "PlayerChangedDuringRepair";
    private const string VoiceRepairSentReason = "VoiceRepairSent";
    private const string VoiceRepairRejectedReason = "VoiceRepairRejected";

    private readonly LavalinkRecoveryClient _recoveryClient = new(routes, clients, options);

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
            return new(Repair.Waiting, NodeUnavailableReason, default);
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

            var reservation = await sessions.ReserveControlAsync(session, RepairPlayerOperation, cancellationToken);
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
                    return new(Repair.Waiting, SdkRefreshPendingReason, evidence);
                }

                decision = new(Repair.Healthy, SdkRefreshedReason, evidence with
                {
                    SdkConnected = true
                });
            }

            if (expectedAttempt is { } attempt && idle is not null &&
                state!.ContainsKey(LavalinkPlayerFields.Track)
                && state[LavalinkPlayerFields.Track] is null
                && sessions.GetReadyAttemptId(session) == attempt)
            {
                idle(attempt);
                return new(Repair.Waiting, ReconcilingIdleTrackReason, evidence);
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
                return new(Repair.Waiting, PendingFilterChangeReason, evidence);
            }

            var pending = await queue.GetPendingStartsAsync(session.GuildId, cancellationToken);
            ensureCurrent();
            if (pending.Count != 0)
            {
                return new(Repair.Waiting, PendingStartReason, evidence);
            }

            if (!AddPlaybackState(session, player, body))
            {
                window.RecordRepair(PlaybackStateUnavailableReason);
                return new(Repair.Waiting, PlaybackStateUnavailableReason, evidence);
            }
        }

        ensureCurrent();
        var latest = ReadVoice(player);
        if (sessions.GetReadyAttemptId(session) != expectedAttempt || player.VoiceChannelId != scope.Channel ||
            (!SameVoice(latest, sdkVoice) && !SameVoice(latest, credentials)))
        {
            window.Reset();
            return new(Repair.Waiting, PlayerChangedDuringRepairReason, evidence);
        }

        restoring?.Invoke();
        var accepted = await _recoveryClient.RepairAsync(node, session.GuildId, body, ensureCurrent, cancellationToken);
        var reason = accepted ? VoiceRepairSentReason : VoiceRepairRejectedReason;
        window.RecordRepair(reason);
        return new(Repair.Waiting, reason, evidence);
    }

    private static bool SameVoice(RecoveryVoice? left, RecoveryVoice? right) =>
        left?.SessionId == right?.SessionId && left?.Endpoint == right?.Endpoint && left?.Token == right?.Token;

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

    /// <summary>Keeps unknown voice evidence distinct from a confirmed absent player.</summary>
    private async Task<(RemotePlayerState Remote, JsonObject? State)> ReadAsync(
        ulong guildId,
        NodeSession node,
        CancellationToken cancellationToken
    )
    {
        var (missing, state) = await _recoveryClient.ReadPlayerAsync(guildId, node, cancellationToken);

        if (state is null)
        {
            return (missing ? RemotePlayerState.Missing : RemotePlayerState.Unknown, null);
        }

        var status = state[LavalinkPlayerFields.State]?[LavalinkPlayerFields.Connected]?.GetValue<bool>() switch
        {
            true => RemotePlayerState.Connected,
            false => RemotePlayerState.Disconnected,
            null => RemotePlayerState.Unknown
        };
        return (status, state);
    }

    private static JsonObject CreateVoicePayload(RecoveryVoice server, ulong channelId)
    {
        return new JsonObject
        {
            [VoiceField] = new JsonObject
            {
                [SessionIdField] = server.SessionId,
                [ChannelIdField] = channelId.ToString(),
                [TokenField] = server.Token,
                [EndpointField] = server.Endpoint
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
            body[LavalinkPlayerFields.Track] = new JsonObject
            {
                [LavalinkPlayerFields.Encoded] = track.ToString()
            };

            body[LavalinkPlayerFields.Paused] = player.State == PlayerState.Paused;

            if (track.IsSeekable && !track.IsLiveStream)
            {
                if (player.Position is not { } position)
                {
                    return false;
                }

                body[LavalinkPlayerFields.Position] = Math.Clamp(
                    (long)position.Position.TotalMilliseconds,
                    0L,
                    Math.Max(0L, (long)track.Duration.TotalMilliseconds - 1)
                );
            }
        }

        var volume = sessions.GetConfirmedVolume(session.GuildId) ?? player.Volume;

        body[VolumeField] = Math.Clamp((int)Math.Round(volume * VolumePercentScale), 0, MaximumVolumePercent);

        var filters = sessions.GetConfirmedFilters(session.GuildId);

        if (filters is not null)
        {
            body[FiltersField] = JsonSerializer.SerializeToNode(LavalinkFilterMapper.ToWire(filters));
        }

        return true;
    }
}
