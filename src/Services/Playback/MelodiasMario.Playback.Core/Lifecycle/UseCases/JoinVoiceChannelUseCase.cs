using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;

namespace MelodiasMario.Playback.Core.Lifecycle.UseCases;

/// <summary>After the host establishes readiness, subscribe before attempting queue continuation.</summary>
public sealed class JoinVoiceChannelUseCase(ILifecycleSessions sessions, ITrackStartTransport transport, TrackStarter trackStarter)
{
    public async Task<PlaybackStartResult> ExecuteAsync(ulong guildId,
        Func<CancellationToken, Task<PlaybackSession?>> joinAsync, Action<PlaybackSession> subscribe,
        Func<PlaybackSession, IPlaybackFeedback> feedback, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var operation = Guid.NewGuid();
        PlaybackSession? session;
        try
        {
            session = await joinAsync(cancellationToken);
        }
        catch (PlaybackSessionExpiredException)
        {
            return new(PlaybackStartStatus.Superseded, operation);
        }
        if (session is null)
        {
            return new(PlaybackStartStatus.NotStarted, operation);
        }

        if (session.GuildId != guildId || !sessions.IsCurrent(session))
        {
            return new(PlaybackStartStatus.Superseded, operation);
        }

        subscribe(session);
        if (transport.HasCurrentTrack(session))
        {
            return new(PlaybackStartStatus.Busy, operation);
        }

        return await trackStarter.StartAsync(new(session, operation, PlaybackStartReason.JoinQueue), feedback(session), cancellationToken);
    }
}
