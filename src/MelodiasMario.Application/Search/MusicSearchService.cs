using API.Responses.MusicSearch;
using MelodiasMario.Application.Search.Constants;
using MelodiasMario.Application.Search.Ports;
using MelodiasMario.Music.Search;

namespace API.Services.MusicSearch;

/// <summary>Owns canonical query validation and capability-based search orchestration.</summary>
/// <param name="gateway">The external provider capability and loading boundary.</param>
public sealed class MusicSearchService(ISearchProviderGateway gateway) : IMusicSearchService
{
    private const int InvalidInputStatus = 400;
    private const int UnprocessableStatus = 422;
    private const int UnavailableStatus = 503;
    private const int MinimumQueryLength = 2;
    private const int MaximumQueryLength = 200;

    /// <inheritdoc />
    public Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken)
    {
        return gateway.GetCapabilitiesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<MusicSearchResponse> SearchAsync(
        string? provider,
        string? kind,
        string? query,
        string? pageToken,
        CancellationToken cancellationToken
    )
    {
        var source = MusicSearchProviders.Find(provider?.Trim())
            ?? throw new MusicSearchException(
                MusicSearchConstants.InvalidProvider,
                "Unknown search provider.",
                InvalidInputStatus
            );
        kind = kind?.Trim()
            .ToLowerInvariant();

        if (kind is not (MusicSearchConstants.TrackKind
            or MusicSearchConstants.PlaylistKind))
        {
            throw new MusicSearchException(MusicSearchConstants.InvalidKind, "Kind must be track or playlist.", InvalidInputStatus);
        }

        query = query?.Trim();

        if (query is null
            || query.Length is < MinimumQueryLength or > MaximumQueryLength
            || query.Any(char.IsControl))
        {
            throw new MusicSearchException(
                MusicSearchConstants.InvalidQuery,
                "Query must contain 2 to 200 characters without control characters.",
                InvalidInputStatus
            );
        }

        if (pageToken is not null)
        {
            throw new MusicSearchException(
                MusicSearchConstants.InvalidPageToken,
                "This search provider does not support continuation tokens.",
                InvalidInputStatus
            );
        }

        if (!gateway.IsEnabled(source.Id))
        {
            throw new MusicSearchException(MusicSearchConstants.ProviderDisabled, "This search provider is disabled.", UnprocessableStatus);
        }

        gateway.AcquireQuota(source.Id);
        var capabilities = await GetCapabilitiesAsync(cancellationToken);
        var capability = capabilities.Single(providerCapability => providerCapability.ProviderId == source.Id);

        if (!capability.SupportsTrackSearch)
        {
            throw new MusicSearchException(
                MusicSearchConstants.ProviderUnavailable,
                "This search provider is unavailable.",
                UnavailableStatus
            );
        }

        if (kind == MusicSearchConstants.PlaylistKind
            && !capability.SupportsPlaylistSearch)
        {
            throw new MusicSearchException(
                MusicSearchConstants.UnsupportedKind,
                "Playlist search is not enabled for this provider. Use a playlist URL instead.",
                UnprocessableStatus
            );
        }

        return await gateway.SearchAsync(source, kind, query, capability.CanEnqueue, cancellationToken);
    }
}
