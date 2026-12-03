using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;
using MelodiasMario.Interface.Service.Persistence.Queue;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Application.Discovery.Recommendations;

/// <summary>Owns recommendation candidate exclusions and host-specific read limits without owning autoplay execution state.</summary>
/// <param name="provider">Loads candidates using the existing host provider policy.</param>
/// <param name="codec">Decodes existing queued source identities.</param>
/// <param name="queue">The canonical queue repository used only to inspect existing waiting entries.</param>
/// <param name="logger">Records invalid queued identities without suppressing provider failures.</param>
public sealed class RecommendationService(
    IRecommendationProvider provider,
    IDiscoveryTrackCodec codec,
    IQueueRepository queue,
    ILogger<RecommendationService> logger
)
{
    private const int DiscordResultLimit = 5;
    private const int HttpResultLimit = 20;
    private const string SourceIdentitySeparator = ":";
    private const string DisplayIdentityPrefix = "name:";
    private const string SpotifySourceName = "spotify";
    private const string YouTubeSourceName = "youtube";

    /// <summary>Excludes the seed, current recent-history snapshot and queued recordings from bounded Discord/autoplay choices.</summary>
    public async Task<IReadOnlyList<DiscoveryTrack>> GetAsync(
        ulong guildId,
        DiscoveryTrack seed,
        Func<IReadOnlyCollection<RecommendationIdentity>> readRecent,
        CancellationToken cancellationToken
    )
    {
        var candidates = await provider.LoadAsync(seed, cancellationToken);

        if (candidates is null)
        {
            return [];
        }

        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Key(seed), Name(seed) };

        foreach (var recent in readRecent())
        {
            excluded.Add(recent.Source);
            excluded.Add(recent.Name);
        }

        var waiting = await queue.GetQueuedItemsAsync(guildId, cancellationToken);

        foreach (var item in waiting)
        {
            try
            {
                var track = codec.Decode(item.TrackIdentifier);
                excluded.Add(Key(track));
                excluded.Add(Name(track));
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Could not inspect queued recommendation identity. QueueItemId={QueueItemId}", item.Id);
            }
        }

        var result = new List<DiscoveryTrack>();

        foreach (var track in candidates)
        {
            if (track.IsLiveStream
                || excluded.Contains(Key(track))
                || excluded.Contains(Name(track)))
            {
                continue;
            }

            excluded.Add(Key(track));
            excluded.Add(Name(track));
            result.Add(track);

            if (result.Count == DiscordResultLimit)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Retains the HTTP read policy: source-radio candidates deduplicated by exact URI, without Discord history filtering.</summary>
    public async Task<IReadOnlyList<DiscoveryTrack>> GetSourceRadioAsync(DiscoveryTrack seed, CancellationToken cancellationToken)
    {
        var candidates = await provider.LoadAsync(seed, cancellationToken);

        if (candidates is null)
        {
            return [];
        }

        var seen = new HashSet<string>(StringComparer.Ordinal) { seed.Uri?.ToString() ?? string.Empty };
        var result = new List<DiscoveryTrack>();

        foreach (var track in candidates)
        {
            if (track.Uri is null || !seen.Add(track.Uri.ToString()))
            {
                continue;
            }

            result.Add(track);

            if (result.Count == HttpResultLimit)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Retains the HTTP adapter's exact source-name support check before issuing a provider request.</summary>
    public static bool SupportsSourceRadio(DiscoveryTrack seed)
    {
        return seed.SourceName is SpotifySourceName or YouTubeSourceName;
    }

    /// <summary>Builds the unchanged source-specific recording exclusion.</summary>
    public static string Key(DiscoveryTrack track)
    {
        return track.SourceName + SourceIdentitySeparator + track.SourceIdentifier;
    }

    /// <summary>Builds the unchanged artist/title exclusion for mirrored recordings.</summary>
    public static string Name(DiscoveryTrack track)
    {
        return DisplayIdentityPrefix + track.Author.Trim() + SourceIdentitySeparator + track.Title.Trim();
    }
}
