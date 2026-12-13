using System.Runtime.CompilerServices;
using Lavalink4NET.Players;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

/// <summary>Resolves each operation against the active player binding. Track tokens expire with the SDK object.</summary>
public sealed class LavalinkControlTransport(LavalinkPlayerRegistry players) : IPlaybackControlTransport
{
    private sealed class TrackIdentity
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    private readonly ConditionalWeakTable<LavalinkTrack, TrackIdentity> _identities = new();

    public ulong GetVoiceChannelId(PlayerHandle player) => players.Resolve(player).VoiceChannelId;

    public float GetVolumePercent(PlayerHandle player) => players.Resolve(player).Volume * 100f;

    public CurrentTrackSnapshot? ReadTrack(PlayerHandle player)
    {
        var connection = players.Resolve(player);
        if (connection.CurrentTrack is not { } track)
        {
            return null;
        }

        var position = connection.Position?.Position ?? TimeSpan.Zero;
        if (position < TimeSpan.Zero)
        {
            position = TimeSpan.Zero;
        }
        else if (track.Duration > TimeSpan.Zero && position > track.Duration)
        {
            position = track.Duration;
        }

        var snapshot = new CurrentTrackSnapshot(_identities.GetValue(track, static _ => new TrackIdentity()).Id,
            track.Author, track.Title, position, track.Duration, track.IsLiveStream, connection.Volume * 100f)
        {
            IsPaused = connection.State == PlayerState.Paused,
            IsSeekable = track.IsSeekable
        };

        if (!ReferenceEquals(connection.CurrentTrack, track))
        {
            throw new PlaybackSessionExpiredException();
        }

        return snapshot;
    }

    public ValueTask StopAsync(PlayerHandle player, CancellationToken cancellationToken) =>
        players.Resolve(player).StopAsync(cancellationToken: cancellationToken);

    public ValueTask SeekAsync(PlayerHandle player, TimeSpan position, CancellationToken cancellationToken) =>
        players.Resolve(player).SeekAsync(position, cancellationToken);

    public ValueTask SetPausedAsync(PlayerHandle player, bool paused, CancellationToken cancellationToken)
    {
        var connection = players.Resolve(player);
        return paused
            ? connection.PauseAsync(cancellationToken: cancellationToken)
            : connection.ResumeAsync(cancellationToken: cancellationToken);
    }

    public async Task<bool> TrySetVolumeAsync(PlayerHandle player, float volume, CancellationToken cancellationToken)
    {
        if (players.Resolve(player) is not LavalinkPlayer writable)
        {
            return false;
        }

        await writable.SetVolumeAsync(volume, cancellationToken).ConfigureAwait(false);
        return true;
    }
}
