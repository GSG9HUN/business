namespace MelodiasMario.Playback.Core.Realtime.Payloads;

public sealed record RepeatModeChangedPayload(
    bool IsRepeating,
    bool IsRepeatingList
);
