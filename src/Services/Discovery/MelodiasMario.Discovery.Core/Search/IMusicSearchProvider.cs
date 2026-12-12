namespace MelodiasMario.Discovery.Core.Search;

/// <summary>Provider-specific capabilities, bounded search budget and stateless queries.</summary>
public interface IMusicSearchProvider
{
    bool IsConfigured
    {
        get;
    }
    MusicSearchProviderOptions Settings(string providerId);
    void Acquire(string providerId);
    Task<NodeInfo> GetNodeInfoAsync(CancellationToken cancellationToken);
    Task<MusicSearchResponse> SearchAsync(MusicSearchProvider source, string kind, string query, bool canEnqueue,
        CancellationToken cancellationToken);
}
