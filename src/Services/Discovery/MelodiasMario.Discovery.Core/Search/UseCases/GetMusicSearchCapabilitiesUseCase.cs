namespace MelodiasMario.Discovery.Core.Search.UseCases;

/// <summary>Combine deployment policy with the actual node's source managers and plugins.</summary>
public sealed class GetMusicSearchCapabilitiesUseCase(IMusicSearchProvider musicSearchProvider)
{
    public async Task<IReadOnlyList<MusicSearchCapabilityResponse>> ExecuteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!musicSearchProvider.IsConfigured)
        {
            return MusicSearchProviders.All.Select(p => new MusicSearchCapabilityResponse(p.Id, false, false, false, "SearchNotConfigured"))
                .ToArray();
        }

        var info = await musicSearchProvider.GetNodeInfoAsync(cancellationToken);
        return MusicSearchProviders.All.Select(provider => GetCapability(provider, info)).ToArray();
    }

    private MusicSearchCapabilityResponse GetCapability(MusicSearchProvider provider, NodeInfo info)
    {
        var settings = musicSearchProvider.Settings(provider.Id);
        var enabled = settings.Enabled && info.Sources.Contains(provider.SourceName);
        var playlists = enabled && settings.PlaylistSearch && provider.SupportsPlaylistSearch && info.HasLavaSearch;
        var reason = settings.Enabled switch
        {
            false => settings.UnavailableReason ?? "ProviderDisabled",
            true when !enabled => "SourceUnavailable",
            true when !settings.CanEnqueue => "EnqueueUnavailable",
            _ => null
        };

        return new MusicSearchCapabilityResponse(provider.Id, enabled, playlists, enabled && settings.CanEnqueue, reason);
    }
}
