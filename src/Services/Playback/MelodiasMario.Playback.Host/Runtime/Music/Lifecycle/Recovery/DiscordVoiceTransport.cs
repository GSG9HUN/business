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

    public async Task SendVoiceUpdateAsync(PlaybackSession session, ulong channelId, CancellationToken cancellationToken) =>
        await sessions.Players.Resolve(session.Player).DiscordClient.SendVoiceUpdateAsync(
            session.GuildId, channelId, false, false, cancellationToken);

    public void ReportFailure(ulong guildId, Exception exception) =>
        logger.LogWarning(exception, "Gateway voice recovery failed. Guild={GuildId}", guildId);
}
