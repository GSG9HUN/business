namespace MelodiasMario.MobileGateway.Clients.Models;

public sealed record TrackSeed(string Source, string Identifier, string Encoded, string Title, string Author, string? Uri);

public sealed record FavoritePage(IReadOnlyList<SavedFavorite> Items, int Total, int Page);

public sealed record SavedFavorite(long Id, string TrackIdentifier, string Title, string Author);

public sealed class DiscoveryUnavailableException(string code, int statusCode) : Exception(code)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}
