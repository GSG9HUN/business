namespace MelodiasMario.Application.Search.Constants;

/// <summary>Defines stable search kind identifiers and safe error/unavailability codes shared by search boundaries.</summary>
public static class MusicSearchConstants
{
    /// <summary>Identifies a track search.</summary>
    public const string TrackKind = "track";

    /// <summary>Identifies a playlist search.</summary>
    public const string PlaylistKind = "playlist";

    /// <summary>Preserves the InvalidProvider search response code.</summary>
    public const string InvalidProvider = "InvalidProvider";

    /// <summary>Preserves the InvalidKind search response code.</summary>
    public const string InvalidKind = "InvalidKind";

    /// <summary>Preserves the InvalidQuery search response code.</summary>
    public const string InvalidQuery = "InvalidQuery";

    /// <summary>Preserves the InvalidPageToken search response code.</summary>
    public const string InvalidPageToken = "InvalidPageToken";

    /// <summary>Preserves the ProviderDisabled search response code.</summary>
    public const string ProviderDisabled = "ProviderDisabled";

    /// <summary>Preserves the ProviderUnavailable search response code.</summary>
    public const string ProviderUnavailable = "ProviderUnavailable";

    /// <summary>Preserves the UnsupportedKind search response code.</summary>
    public const string UnsupportedKind = "UnsupportedKind";

    /// <summary>Preserves the SearchNotConfigured search response code.</summary>
    public const string SearchNotConfigured = "SearchNotConfigured";

    /// <summary>Preserves the SourceUnavailable search response code.</summary>
    public const string SourceUnavailable = "SourceUnavailable";

    /// <summary>Preserves the EnqueueUnavailable search response code.</summary>
    public const string EnqueueUnavailable = "EnqueueUnavailable";

    /// <summary>Preserves the InvalidProviderResponse search response code.</summary>
    public const string InvalidProviderResponse = "InvalidProviderResponse";

    /// <summary>Preserves the ProviderRateLimited search response code.</summary>
    public const string ProviderRateLimited = "ProviderRateLimited";

    /// <summary>Preserves the ProviderTimeout search response code.</summary>
    public const string ProviderTimeout = "ProviderTimeout";

    /// <summary>Preserves the ProviderFailure search response code.</summary>
    public const string ProviderFailure = "ProviderFailure";

    /// <summary>Preserves the CanonicalUrlUnavailable search response code.</summary>
    public const string CanonicalUrlUnavailable = "CanonicalUrlUnavailable";
}
