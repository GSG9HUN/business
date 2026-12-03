using API.Responses.MusicSearch;
using MelodiasMario.Music.Search;

namespace MelodiasMario.Application.Search.Ports;

/// <summary>Defines deployment capability and source loading without HTTP or SDK types.</summary>
public interface ISearchProviderGateway
{
    /// <summary>Returns whether the deployed provider is enabled.</summary>
    bool IsEnabled(string providerId);

    /// <summary>Reserves the existing provider quota or raises the existing safe error.</summary>
    void AcquireQuota(string providerId);

    /// <summary>Reads deployed search capabilities.</summary>
    Task<IReadOnlyList<MusicSearchCapabilityResponse>> GetCapabilitiesAsync(CancellationToken cancellationToken);

    /// <summary>Loads validated input from the configured provider.</summary>
    Task<MusicSearchResponse> SearchAsync(
        MusicSearchProvider source,
        string kind,
        string query,
        bool canEnqueue,
        CancellationToken cancellationToken
    );
}
