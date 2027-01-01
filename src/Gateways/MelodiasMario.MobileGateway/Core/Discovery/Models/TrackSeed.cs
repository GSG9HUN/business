namespace MelodiasMario.MobileGateway.Clients.Models;

/// <summary>Represents the captured playback source.</summary>
public sealed record TrackSeed(string Source, string Identifier, string Encoded, string Title, string Author, string? Uri);
