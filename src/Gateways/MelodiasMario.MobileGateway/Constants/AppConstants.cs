namespace MelodiasMario.MobileGateway.Constants;

/// <summary>Defines shared mobile playback, queue and playlist limits.</summary>
internal static class AppConstants
{
    /// <summary>Smallest accepted output percentage, including mute.</summary>
    internal const int MinimumVolumePercent = 0;

    /// <summary>Largest accepted output percentage.</summary>
    internal const int MaximumVolumePercent = 200;

    /// <summary>Smallest valid playlist identifier.</summary>
    internal const long MinimumPlaylistId = 1;

    /// <summary>Track numbers in playlist and queue requests are one-based.</summary>
    internal const int FirstTrackNumber = 1;

    /// <summary>Queue move requests use zero-based indices.</summary>
    internal const int FirstTrackIndex = 0;

    /// <summary>A newly created or rejected playlist contains no tracks.</summary>
    internal const int EmptyTrackCount = 0;

    /// <summary>An empty playlist has zero seconds of playback.</summary>
    internal const int EmptyDurationSeconds = 0;
}
