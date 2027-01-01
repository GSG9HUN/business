namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>Groups one ordered page with its independently advancing playback and queue revisions.</summary>
public sealed record PlaybackEventBatch(
    long Head,
    IReadOnlyList<CommittedPlaybackEvent> Events,
    long PlaybackVersion,
    long QueueVersion
);
