namespace MelodiasMario.Discovery.Core.Favorites.Models;

/// <summary>The authenticated owner is supplied separately and never taken from the payload.</summary>
public abstract record FavoriteRequest
{
    private FavoriteRequest()
    {
    }

    public sealed record List(int Page, bool Clamp) : FavoriteRequest;
    public sealed record Save(FavoriteSource Track) : FavoriteRequest;
    public sealed record Current(FavoriteSource Track) : FavoriteRequest;
    public sealed record Play(long Id) : FavoriteRequest;
    public sealed record Remove(long Id) : FavoriteRequest;
}
