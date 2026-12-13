using Lavalink4NET.Players;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

/// <summary>Stages SDK preparation separately from the single remote playback write.</summary>
public sealed class LavalinkTrackStartTransport(LavalinkPlayerRegistry players, PlaybackRemoteProbe probe) : ITrackStartTransport
{
    public bool HasCurrentTrack(PlaybackSession session) => players.Resolve(session.Player).CurrentTrack is not null;

    public async Task<PreparedTrack> PrepareAsync(PlaybackSession session, string serializedTrack,
        PlaybackResumeOptions? resume, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var player = players.Resolve(session.Player);
        LavalinkTrack track;
        try
        {
            track = LavalinkTrack.Parse(serializedTrack, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new InvalidTrackEncodingException(exception);
        }

        var playable = await track.GetPlayableTrackAsync(cancellationToken: cancellationToken);
        var encoded = playable.ToString();
        var node = player.SessionId;
        if (string.IsNullOrWhiteSpace(node))
        {
            throw new InvalidOperationException("Player has no node session.");
        }

        return new PreparedTrack(probe.NodeAddress, node, encoded, player.CurrentTrack?.ToString(),
            () => player.SessionId == node && ReferenceEquals(players.TryResolve(session.Player), player), async token =>
            {
                if (resume is { IsPaused: true })
                {
                    await probe.StartPausedAsync(node, session.GuildId, encoded, resume.Position, token);
                    await player.RefreshAsync(token);
                }
                else
                {
                    await player.PlayAsync(playable, new TrackPlayProperties { StartPosition = resume?.Position }, token);
                }
            });
    }
}
