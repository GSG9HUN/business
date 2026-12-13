namespace MelodiasMario.Discovery.Core.Search;

/// <summary>Reads provider track encodings in source order without joining a player.</summary>
public interface IPlaybackTrackProvider
{
    Task<PlaybackTracks> LoadAsync(string identifier, CancellationToken cancellationToken);
}
