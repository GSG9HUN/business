namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Contains a playlist catalog mutation outcome and normalized creation values.</summary>
/// <param name="Status">The observed mutation status.</param>
/// <param name="Name">The normalized name used by the mutation, when applicable.</param>
/// <param name="Id">The created durable identifier, when applicable.</param>
public sealed record PlaylistCatalogMutationResult(PlaylistCatalogStatus Status, string? Name = null, long? Id = null);
