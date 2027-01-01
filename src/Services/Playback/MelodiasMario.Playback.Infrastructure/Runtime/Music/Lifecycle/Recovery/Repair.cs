namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>
/// Describes the next action after remote player inspection.
/// </summary>
public enum Repair
{
    Healthy,
    Waiting,
    Rejoin,
    Restore,
    RefreshVoice
}
