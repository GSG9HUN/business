namespace MelodiasMario.Playlists.Core.Playlists.Models;

public sealed record TrackChange(TrackChangeStatus Status, int SavedCount = 0);
