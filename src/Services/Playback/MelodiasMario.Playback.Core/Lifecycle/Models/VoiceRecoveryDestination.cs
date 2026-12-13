namespace MelodiasMario.Playback.Core.Lifecycle.Models;

public sealed record VoiceRecoveryDestination(ulong VoiceChannelId, ulong TextChannelId, bool Persistent);
