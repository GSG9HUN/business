using MelodiasMario.Discovery.Core.Search;
using MelodiasMario.Discovery.Core.Search.UseCases;

namespace API.Services.MusicSearch;

/// <summary>Use the same Discovery operations in-process until the search route switches.</summary>
internal sealed class LocalMusicSearchService(GetMusicSearchCapabilitiesUseCase getMusicSearchCapabilitiesUseCase,
    SearchMusicUseCase searchMusicUseCase) : IMusicSearchService
{
    public Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken) =>
        getMusicSearchCapabilitiesUseCase.ExecuteAsync(cancellationToken);

    public Task<MusicSearchResponse> SearchAsync(string? provider, string? kind, string? query, string? pageToken,
        CancellationToken cancellationToken) =>
        searchMusicUseCase.ExecuteAsync(provider, kind, query, pageToken, cancellationToken);
}
