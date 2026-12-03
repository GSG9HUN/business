using System.Text.Json;
using API.Responses.MusicSearch;
using MelodiasMario.Application.Search.Constants;
using MelodiasMario.Application.Search.Ports;
using MelodiasMario.Music.Search;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace API.Services.MusicSearch;

/// <summary>Isolates Lavalink discovery, HTTP retrieval, deployment options and provider quotas.</summary>
public sealed class LavalinkSearchGateway(
    LavalinkSearchClient client,
    IOptions<MusicSearchOptions> options,
    IMemoryCache cache,
    MusicSearchQuota quota
) : ISearchProviderGateway
{
    private const string NodeInfoQuotaKey = "node-info";
    private const string NodeInfoPath = "v4/info";
    private const string SourceManagersProperty = "sourceManagers";
    private const string PluginsProperty = "plugins";
    private const string PluginNameProperty = "name";
    private const string LavaSearchPluginName = "lavasearch-plugin";
    private const string SearchPrefixSeparator = ":";
    private const int CapabilityCacheSeconds = 30;
    private const string PlaylistSearchPath = "v4/loadsearch?query=";
    private const string PlaylistSearchParameters = "&types=playlist";
    private const string TrackSearchPath = "v4/loadtracks?identifier=";

    /// <inheritdoc />
    public async Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.Value.Password))
        {
            return MusicSearchProviders.All.Select(provider => new MusicSearchCapabilityResponse(
                    ProviderId: provider.Id,
                    SupportsTrackSearch: false,
                    SupportsPlaylistSearch: false,
                    CanEnqueue: false,
                    UnavailableReason: MusicSearchConstants.SearchNotConfigured
                ))
                .ToArray();
        }

        var info = await GetNodeInfoAsync(cancellationToken);
        return MusicSearchProviders.All.Select(provider =>
        {
            var settings = Settings(provider.Id);
            var enabled = settings.Enabled && info.Sources.Contains(provider.SourceName);
            var reason = !settings.Enabled
                ? settings.UnavailableReason ?? MusicSearchConstants.ProviderDisabled
                : !enabled ? MusicSearchConstants.SourceUnavailable : !settings.CanEnqueue ? MusicSearchConstants.EnqueueUnavailable : null;
            return new MusicSearchCapabilityResponse(
                ProviderId: provider.Id,
                SupportsTrackSearch: enabled,
                SupportsPlaylistSearch: enabled
                    && settings.PlaylistSearch
                    && provider.SupportsPlaylistSearch
                    && info.HasLavaSearch,
                CanEnqueue: enabled && settings.CanEnqueue,
                UnavailableReason: reason
            );
        })
            .ToArray();
    }

    /// <inheritdoc />
    public bool IsEnabled(string providerId) => Settings(providerId).Enabled;

    /// <inheritdoc />
    public void AcquireQuota(string providerId) => quota.Acquire(providerId);

    /// <inheritdoc />
    public async Task<MusicSearchResponse> SearchAsync(
        MusicSearchProvider source,
        string kind,
        string query,
        bool canEnqueue,
        CancellationToken cancellationToken
    )
    {
        var identifier = Uri.EscapeDataString(source.Prefix + SearchPrefixSeparator + query);
        var path = kind == MusicSearchConstants.PlaylistKind
            ? PlaylistSearchPath + identifier + PlaylistSearchParameters
            : TrackSearchPath + identifier;
        using var document = await client.GetAsync(path, cancellationToken);
        return document is null
            ? new MusicSearchResponse([])
            : MusicSearchResultMapper.Map(document.RootElement, source, kind, canEnqueue, options.Value.MaxResults);
    }

    /// <summary>Reads provider rollout settings without changing defaults.</summary>
    private MusicSearchProviderOptions Settings(string id)
    {
        return options.Value.Providers.GetValueOrDefault(id) ?? new MusicSearchProviderOptions();
    }

    /// <summary>
    /// Reads and validates Lavalink source managers and plugins, caching capabilities for thirty seconds.
    /// </summary>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get node info result.</returns>
    private async Task<NodeInfo> GetNodeInfoAsync(CancellationToken cancellationToken)
    {
        var key = (typeof(MusicSearchService), options.Value.BaseAddress);

        if (cache.TryGetValue<NodeInfo>(key, out var cached))
        {
            return cached!;
        }

        quota.Acquire(NodeInfoQuotaKey);
        using var document = await client.GetAsync(NodeInfoPath, cancellationToken);

        if (document is null)
        {
            throw new MusicSearchException(MusicSearchConstants.InvalidProviderResponse, "Missing search service information.");
        }

        var sources = MusicSearchResultMapper.Property(document.RootElement, SourceManagersProperty);
        var plugins = MusicSearchResultMapper.Property(document.RootElement, PluginsProperty);

        if (sources.ValueKind != JsonValueKind.Array
            || plugins.ValueKind != JsonValueKind.Array
            || sources.EnumerateArray()
                .Any(sourceName => sourceName.ValueKind != JsonValueKind.String))
        {
            throw new MusicSearchException(MusicSearchConstants.InvalidProviderResponse, "Invalid search service information.");
        }

        var info = new NodeInfo(
            sources.EnumerateArray()
                .Select(sourceName => sourceName.GetString()!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase),
            plugins.EnumerateArray()
                .Any(plugin => MusicSearchResultMapper.Property(plugin, PluginNameProperty)
                    .ToString()
                    .Equals(LavaSearchPluginName, StringComparison.OrdinalIgnoreCase))
        );
        cache.Set(key, info, TimeSpan.FromSeconds(CapabilityCacheSeconds));
        return info;
    }
}
