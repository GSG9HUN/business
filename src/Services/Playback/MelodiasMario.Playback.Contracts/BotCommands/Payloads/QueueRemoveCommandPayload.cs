namespace MelodiasMario.Playback.Contracts.BotCommands.Payloads;

/// <summary>
/// Carries immutable queue remove command values within Playback.
/// </summary>
/// <param name = "TrackNumber">The one-based track number used by the public queue or playlist operation.</param>
public sealed record QueueRemoveCommandPayload(int TrackNumber);
