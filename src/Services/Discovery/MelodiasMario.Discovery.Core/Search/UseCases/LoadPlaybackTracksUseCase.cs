namespace MelodiasMario.Discovery.Core.Search.UseCases;

/// <summary>Resolves an explicit HTTP source or a supported provider query for the playback owner.</summary>
public sealed class LoadPlaybackTracksUseCase(IPlaybackTrackProvider provider)
{
    public Task<PlaybackTracks> ExecuteAsync(string query, string mode, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var input = query.Trim();
        if (Uri.TryCreate(input, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
        {
            return provider.LoadAsync(input, cancellationToken);
        }

        var providerId = mode switch
        {
            "YouTube" => "ytsearch",
            "YouTubeMusic" => "ytmsearch",
            "SoundCloud" => "scsearch",
            "Spotify" => "sptfy",
            "AppleMusic" => "amsearch",
            "Deezer" => "dzsearch",
            "YandexMusic" => "ymsearch",
            "Bandcamp" => "bcsearch",
            _ => null
        };
        var source = MusicSearchProviders.Find(providerId) ?? throw new ArgumentException("Unsupported search mode.", nameof(mode));
        var colon = input.IndexOf(':');
        if (colon > 0 && SearchQueryMode.Resolve(input, "") == providerId && Uri.TryCreate(input, UriKind.Absolute, out _))
        {
            input = input[(colon + 1)..].Trim();
            ArgumentException.ThrowIfNullOrWhiteSpace(input);
        }

        return provider.LoadAsync(source.Prefix + ":" + input, cancellationToken);
    }
}
