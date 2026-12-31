using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Core.Lifecycle.Internal;

/// <summary>Publishes a player only after readiness, audio restoration and a final registration check.</summary>
public sealed class PlayerConnection<TFilters>(PlaybackSessionStore<TFilters> sessions, IPlayerConnection connection,
    Func<ulong, CancellationToken, Task<(float? Volume, TFilters? Filters)>>? loadAudio = null)
    : IPlaybackSessionValidator
    where TFilters : class
{
    public Task<PlaybackSession> JoinAsync(ulong guildId, ulong channelId, Action<Task> observe,
        CancellationToken cancellationToken) =>
        sessions.JoinAsync(guildId,
            () => connection.PrepareAsync(cancellationToken),
            () => connection.JoinAsync(guildId, channelId, cancellationToken),
            async handle =>
            {
                await connection.WaitUntilReadyAsync(handle, cancellationToken).ConfigureAwait(false);

                if (loadAudio is not null)
                {
                    await sessions.LoadAudioOnceAsync(handle, () => loadAudio(guildId, cancellationToken));
                }

                await connection.RestoreAsync(handle, sessions.GetConfirmedVolume(guildId), cancellationToken)
                    .ConfigureAwait(false);
                if (!await connection.IsRegisteredAsync(handle, cancellationToken).ConfigureAwait(false))
                {
                    throw new PlaybackSessionExpiredException();
                }
            },
            (handle, invoked) => connection.CleanupAsync(guildId, handle, invoked),
            cancellationToken, observe);

    public async Task<bool> ValidateExistingAsync(PlaybackSession session, CancellationToken cancellationToken) =>
        sessions.IsCurrent(session)
        && await connection.ValidateAsync(session.Player, cancellationToken).WaitAsync(cancellationToken).ConfigureAwait(false)
        && await connection.IsRegisteredAsync(session.Player, cancellationToken).ConfigureAwait(false)
        && sessions.IsCurrent(session);
}
