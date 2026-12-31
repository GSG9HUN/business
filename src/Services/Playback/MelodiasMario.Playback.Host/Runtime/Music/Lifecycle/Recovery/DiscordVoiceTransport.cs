using DSharpPlus;
using Lavalink4NET;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

internal sealed class DiscordVoiceTransport(
    IAudioService audioService,
    GuildPlaybackSessions sessions,
    PlayerRecovery recovery,
    GatewaySessions gateway,
    DiscordClient discord,
    DiscordVoiceRecovery voiceRecovery,
    IOptions<PlaybackLifecycleOptions> options,
    ILogger<DiscordVoiceTransport> logger) : IDiscordVoiceTransport
{
    public TimeSpan JoinDeadline => options.Value.JoinDeadline;

    public string? GetSessionId(PlayerHandle player) => sessions.Players.TryResolve(player)?.SessionId;

    public async Task<bool> IsRegisteredAsync(PlaybackSession session, CancellationToken cancellationToken)
    {
        var registered = await audioService.Players.GetPlayerAsync(session.GuildId, cancellationToken);
        return registered is not null && ReferenceEquals(registered, sessions.Players.TryResolve(session.Player));
    }

    public async Task<bool> RefreshAsync(PlayerHandle player, CancellationToken cancellationToken)
    {
        var connection = sessions.Players.Resolve(player);
        await connection.RefreshAsync(cancellationToken);
        return connection.ConnectionState.IsConnected;
    }

    public async Task SendVoiceUpdateAsync(PlaybackSession session, ulong channelId, CancellationToken cancellationToken)
    {
        // This path is also used for a transient null voice event after READY outside 24/7 mode.
        var epoch = gateway.Epoch;
        var connection = recovery.ConnectionNumber;
        var remote = await recovery.ProbeAsync(session.GuildId, cancellationToken);
        var registered = await IsRegisteredAsync(session, cancellationToken);
        var player = sessions.Players.TryResolve(session.Player);
        var reason = remote switch
        {
            RemotePlayerState.Connected => "RemoteConnected",
            RemotePlayerState.Unknown => "RemoteStateUnknown",
            _ when !registered || player is null || !sessions.Store.IsCurrent(session) => "OwnershipChanged",
            _ when !recovery.Online || connection != recovery.ConnectionNumber || epoch != gateway.Epoch => "ConnectionChanged",
            _ => null
        };

        if (reason is null && player is not null)
        {
            if (!discord.Guilds.TryGetValue(session.GuildId, out var guild) || guild.IsUnavailable)
            {
                reason = "DiscordGuildUnavailable";
            }
            else
            {
                var botId = discord.CurrentUser.Id;
                var cached = VoiceObservation.FromCache(guild, botId);
                var state = await voiceRecovery.ResolveAsync(guild, botId, cached, channelId, cancellationToken);
                if (state.ChannelId is > 0 && state.ChannelId != channelId)
                {
                    reason = "DiscordChannelMismatch";
                }
                else if (epoch != gateway.Epoch || !recovery.Online || connection != recovery.ConnectionNumber ||
                    !sessions.Store.IsCurrent(session) || !cached.Unchanged(VoiceObservation.FromCache(guild, botId)))
                {
                    reason = "ObservationChanged";
                }
                else
                {
                    var scope = new RecoveryScope(session.Generation, connection, epoch, channelId);
                    // The SDK handles these events itself. The periodic worker re-probes the player
                    // and can still perform a voice-only PATCH if the SDK did not repair it.
                    await voiceRecovery.RequestAsync(session.GuildId, botId, scope,
                        async token => await player.DiscordClient.SendVoiceUpdateAsync(session.GuildId, channelId, false, false, token),
                        cancellationToken);
                }
            }
        }

        logger.LogInformation("Gateway voice recovery. Guild={GuildId} Generation={Generation} " +
            "Registered={Registered} SdkConnected={SdkConnected} Remote={Remote} Target={Target} " +
            "Decision={Decision} Reason={Reason}", session.GuildId, session.Generation, registered,
            player?.ConnectionState.IsConnected, remote, channelId, reason is null ? "RefreshVoice" : "Preserve",
            reason ?? "RemoteVoiceUnavailable");
    }

    public void ReportFailure(ulong guildId, Exception exception) =>
        logger.LogWarning(exception, "Gateway voice recovery failed. Guild={GuildId}", guildId);
}
