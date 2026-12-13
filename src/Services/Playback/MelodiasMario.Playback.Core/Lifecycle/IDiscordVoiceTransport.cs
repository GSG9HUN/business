using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle;

public interface IDiscordVoiceTransport
{
    TimeSpan JoinDeadline
    {
        get;
    }
    string? GetSessionId(PlayerHandle player);
    Task<bool> IsRegisteredAsync(PlaybackSession session, CancellationToken cancellationToken);
    Task<bool> RefreshAsync(PlayerHandle player, CancellationToken cancellationToken);
    Task SendVoiceUpdateAsync(PlaybackSession session, ulong channelId, CancellationToken cancellationToken);
    void ReportFailure(ulong guildId, Exception exception);
}
