namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

public sealed record TrackSeed(string Source, string Identifier, string Encoded, string Title, string Author, string? Uri);
