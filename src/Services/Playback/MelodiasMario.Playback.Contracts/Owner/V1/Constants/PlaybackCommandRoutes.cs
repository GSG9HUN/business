namespace MelodiasMario.Playback.Contracts.Owner.V1.Constants;

/// <summary>Defines HTTP routes for playback commands and their events.</summary>
public static class PlaybackCommandRoutes
{
    /// <summary>Base route for playback commands.</summary>
    public const string Root = "/internal/v1/playback";

    /// <summary>Submits a command or reads its status by ID.</summary>
    public const string Commands = "/commands";

    /// <summary>Polls confirmed playback events.</summary>
    public const string Events = "/events";
}
