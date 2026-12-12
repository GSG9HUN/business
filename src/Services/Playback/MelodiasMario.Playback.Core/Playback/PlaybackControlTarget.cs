namespace MelodiasMario.Playback.Core.Playback;

/// <summary>Guild and caller voice identity captured at the command boundary.</summary>
public readonly record struct PlaybackControlTarget(ulong GuildId, ulong? VoiceGuildId, ulong? VoiceChannelId);
