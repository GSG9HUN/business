namespace MelodiasMario.Discovery.Contracts.Search;

/// <summary>Uses the signed subject of the private Playback request for user identity.</summary>
public sealed record PlaybackLoadRequest(string Query, string Mode);
