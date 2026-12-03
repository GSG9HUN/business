using MelodiasMario.Interface.Service.Persistence.Models.Playlists;

namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Contains provider status and source tracks ready for an atomic playlist snapshot.</summary>
/// <param name="IsFailed">Whether the provider reported a failed load.</param>
/// <param name="Tracks">Ordered tracks carrying their unchanged encoded identities.</param>
public sealed record PlaylistTrackLoadResult(bool IsFailed, IReadOnlyList<PlaylistTrackCreateRecord> Tracks);
