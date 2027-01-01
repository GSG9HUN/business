namespace MelodiasMario.MobileGateway.Clients.Models;

/// <summary>Identifies a saved track independently of the provider envelope.</summary>
public sealed record SavedFavorite(long Id, string TrackIdentifier, string Title, string Author);
