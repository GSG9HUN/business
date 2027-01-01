namespace MelodiasMario.Playback.Contracts.Owner.V1.Constants;

/// <summary>Defines the request limits shared by Playback and its clients.</summary>
public static class PlaybackReadLimits
{
    /// <summary>Maximum number of identifiers in a single batch read.</summary>
    public const int MaximumBatchSize = 1000;
}
