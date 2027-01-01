namespace MelodiasMario.MobileGateway.Core.Playlists.Models;

/// <summary>Identifies one occurrence even when the same track appears multiple times.</summary>
public readonly record struct QueueOccurrence(long Id, string Identifier, string Url);
