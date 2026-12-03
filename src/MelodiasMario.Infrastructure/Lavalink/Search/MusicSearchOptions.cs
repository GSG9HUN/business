namespace API.Services.MusicSearch;

/// <summary>
/// Configures the Lavalink search endpoint, timeout, result limit, and provider rollout settings.
/// </summary>
public sealed class MusicSearchOptions
{
    private const string DefaultBaseAddress = "http://localhost:2333/";
    private const int DefaultTimeoutSeconds = 10;
    private const int DefaultMaximumResults = 20;

    /// <summary>
    /// The base address of the Lavalink server used for music searches.
    /// </summary>
    public string BaseAddress { get; set; } = DefaultBaseAddress;

    /// <summary>
    /// The password used to authenticate requests to Lavalink.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// The maximum duration of a music search request, in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

    /// <summary>
    /// The maximum number of search results returned to the client.
    /// </summary>
    public int MaxResults { get; set; } = DefaultMaximumResults;

    /// <summary>
    /// The search capabilities configured for each supported provider.
    /// </summary>
    public Dictionary<string, MusicSearchProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
