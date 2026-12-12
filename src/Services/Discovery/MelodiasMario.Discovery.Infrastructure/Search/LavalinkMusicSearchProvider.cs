using System.Text.Json;
using MelodiasMario.Discovery.Core.Search;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Discovery.Infrastructure.Search;

/// <summary>Read-only REST provider. No Discord client, player or session is created here.</summary>
public sealed class LavalinkMusicSearchProvider(LavalinkSearchClient client, IOptions<MusicSearchOptions> options,
    IMemoryCache cache, MusicSearchQuota quota) : IMusicSearchProvider
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Value.Password);

    public void Acquire(string providerId) => quota.Acquire(providerId);

    public async Task<MusicSearchResponse> SearchAsync(MusicSearchProvider source, string kind, string query,
        bool canEnqueue, CancellationToken cancellationToken)
    {
        var identifier = Uri.EscapeDataString(source.Prefix + ":" + query);
        var path = kind == "playlist" ? $"v4/loadsearch?query={identifier}&types=playlist" : $"v4/loadtracks?identifier={identifier}";
        using var document = await client.GetAsync(path, cancellationToken);
        return document is null ? new MusicSearchResponse([]) : MusicSearchResultMapper.Map(document.RootElement, source, kind, canEnqueue, options.Value.MaxResults);
    }

    /// <summary>
    /// Returns a provider&apos;s deployment options or disabled defaults when no options exist.
    /// </summary>
    /// <param name="id">The id value for this operation.</param>
    /// <returns>The computed settings result.</returns>
    public MusicSearchProviderOptions Settings(string id) => options.Value.Providers.GetValueOrDefault(id) ?? new MusicSearchProviderOptions();

    /// <summary>
    /// Reads and validates Lavalink source managers and plugins, caching capabilities for thirty seconds.
    /// </summary>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>The computed get node info result.</returns>
    public async Task<NodeInfo> GetNodeInfoAsync(CancellationToken cancellationToken)
    {
        var key = (typeof(LavalinkMusicSearchProvider), options.Value.BaseAddress);

        if (cache.TryGetValue<NodeInfo>(key, out var cached))
        {
            return cached!;
        }

        quota.Acquire("node-info");
        using var document = await client.GetAsync("v4/info", cancellationToken);

        if (document is null)
        {
            throw new MusicSearchException("InvalidProviderResponse", "Missing search service information.");
        }

        var sources = MusicSearchResultMapper.Property(document.RootElement, "sourceManagers");
        var plugins = MusicSearchResultMapper.Property(document.RootElement, "plugins");

        if (sources.ValueKind != JsonValueKind.Array
            || plugins.ValueKind != JsonValueKind.Array
            || sources.EnumerateArray()
                .Any(s => s.ValueKind != JsonValueKind.String))
        {
            throw new MusicSearchException("InvalidProviderResponse", "Invalid search service information.");
        }

        var info = new NodeInfo(sources.EnumerateArray()
            .Select(s => s.GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase), plugins.EnumerateArray()
                .Any(p => MusicSearchResultMapper.Property(p, "name")
                    .ToString()
                    .Equals("lavasearch-plugin", StringComparison.OrdinalIgnoreCase)));
        cache.Set(key, info, TimeSpan.FromSeconds(30));
        return info;
    }
}
