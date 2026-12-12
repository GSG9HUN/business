namespace MelodiasMario.Discovery.Core.Search.UseCases;

/// <summary>Reject invalid queries before consuming quota and check the requested provider capability before loading.</summary>
public sealed class SearchMusicUseCase(IMusicSearchProvider musicSearchProvider,
    GetMusicSearchCapabilitiesUseCase getMusicSearchCapabilitiesUseCase)
{
    public async Task<MusicSearchResponse> ExecuteAsync(
        string? provider,
        string? kind,
        string? query,
        string? pageToken,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = MusicSearchProviders.Find(provider?.Trim()) ?? throw new MusicSearchException("InvalidProvider", "Unknown search provider.", 400);
        kind = kind?.Trim()
            .ToLowerInvariant();

        if (kind is not ("track" or "playlist"))
        {
            throw new MusicSearchException("InvalidKind", "Kind must be track or playlist.", 400);
        }

        query = query?.Trim();

        if (query is null
            || query.Length is < 2 or > 200
            || query.Any(char.IsControl))
        {
            throw new MusicSearchException("InvalidQuery", "Query must contain 2 to 200 characters without control characters.", 400);
        }

        if (pageToken is not null)
        {
            throw new MusicSearchException("InvalidPageToken", "This search provider does not support continuation tokens.", 400);
        }

        if (!musicSearchProvider.Settings(source.Id).Enabled)
        {
            throw new MusicSearchException("ProviderDisabled", "This search provider is disabled.", 422);
        }

        musicSearchProvider.Acquire(source.Id);
        var capability = (await getMusicSearchCapabilitiesUseCase.ExecuteAsync(cancellationToken)).Single(p => p.ProviderId == source.Id);

        if (!capability.SupportsTrackSearch)
        {
            throw new MusicSearchException("ProviderUnavailable", "This search provider is unavailable.", 503);
        }

        if (kind == "playlist" && !capability.SupportsPlaylistSearch)
        {
            throw new MusicSearchException("UnsupportedKind", "Playlist search is not enabled for this provider. Use a playlist URL instead.", 422);
        }

        return await musicSearchProvider.SearchAsync(source, kind, query, capability.CanEnqueue, cancellationToken);
    }
}
