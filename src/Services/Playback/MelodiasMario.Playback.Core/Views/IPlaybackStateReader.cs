namespace MelodiasMario.Playback.Core.Views;

/// <summary>Reads persisted state independently of the live player and mutation workflows.</summary>
public interface IPlaybackStateReader
{
    /// <summary>Returns null when this guild has no playback checkpoint.</summary>
    Task<PlaybackStateRecord?> StateAsync(ulong guildId, CancellationToken cancellationToken);
}
