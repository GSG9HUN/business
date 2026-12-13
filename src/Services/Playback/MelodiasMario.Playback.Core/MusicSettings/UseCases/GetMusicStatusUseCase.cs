using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

/// <summary>Reports a bounded node health read only for the captured player generation.</summary>
public sealed class GetMusicStatusUseCase(IPlaybackControlSessions sessions, IQueueRepository queueRepository)
{
    public async Task<(int Waiting, MusicHealth Health)?> ExecuteAsync(ulong guildId,
        Func<PlaybackSession, CancellationToken, Task> probeAsync, CancellationToken cancellationToken)
    {
        var session = sessions.CaptureCurrent(guildId);
        var waiting = await queueRepository.GetQueuedItemsAsync(guildId, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (session is null)
        {
            return sessions.CaptureCurrent(guildId) is null ? (waiting.Count, MusicHealth.Unchecked) : null;
        }

        if (!sessions.IsCurrent(session))
        {
            return null;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        var health = MusicHealth.Ready;
        try
        {
            await probeAsync(session, deadline.Token).WaitAsync(deadline.Token);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            health = MusicHealth.Unavailable;
        }

        return sessions.IsCurrent(session) ? (waiting.Count, health) : null;
    }
}
