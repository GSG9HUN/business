namespace MelodiasMario.Discovery.Contracts.Favorites;

public sealed record FavoriteSourceRequest(string Source, string Identifier, string Encoded, string Title, string Author);
