namespace MelodiasMario.Playback.Host.Runtime.Music;

/// <summary>Resolve explicit aliases, then known hosts, then the keyword default. Unknown absolute URIs remain direct.</summary>
internal static class SearchQueryMode
{
    public static string? Resolve(string input, string defaultQueryMode)
    {
        if (input.Contains(':'))
        {
            var prefix = input.Split(':')[0].ToLowerInvariant();
            switch (prefix)
            {
                case "sptfy" or "spotify":
                    return "sptfy";
                case "scsearch" or "soundcloud":
                    return "scsearch";
                case "ytmsearch" or "youtubemusic":
                    return "ytmsearch";
                case "ytsearch" or "youtube":
                    return "ytsearch";
                case "amsearch" or "applemusic":
                    return "amsearch";
                case "dzsearch" or "deezer":
                    return "dzsearch";
                case "ymsearch" or "yandexmusic":
                    return "ymsearch";
                case "bcsearch" or "bandcamp":
                    return "bcsearch";
            }
        }

        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
        {
            return defaultQueryMode switch
            {
                "ytm" => "ytmsearch",
                "sc" => "scsearch",
                "sp" => "sptfy",
                _ => "ytsearch"
            };
        }

        var host = uri.Host.ToLowerInvariant();
        return host switch
        {
            "www.youtube.com" or "youtube.com" or "m.youtube.com" or "youtu.be" => "ytsearch",
            "music.youtube.com" => "ytmsearch",
            "soundcloud.com" or "m.soundcloud.com" => "scsearch",
            "open.spotify.com" => "sptfy",
            "music.apple.com" => "amsearch",
            "www.deezer.com" or "deezer.com" => "dzsearch",
            "music.yandex.ru" or "yandex.ru" => "ymsearch",
            "bandcamp.com" => "bcsearch",
            _ => null
        };
    }
}
