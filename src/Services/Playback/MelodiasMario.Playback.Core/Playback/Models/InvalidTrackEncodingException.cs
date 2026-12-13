namespace MelodiasMario.Playback.Core.Playback.Models;

/// <summary>Only a corrupt stored occurrence may be skipped during preparation.</summary>
public sealed class InvalidTrackEncodingException(Exception innerException) : Exception("Invalid queue track encoding.", innerException);
