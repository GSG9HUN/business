namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>
/// Carries immutable bot control command channel context values within Playback.
/// </summary>
/// <param name = "VoiceChannelId">The voice channel id value used by this storage contract.</param>
/// <param name = "TextChannelId">The text channel id value used by this storage contract.</param>
public sealed record BotControlCommandChannelContext(ulong? VoiceChannelId, ulong? TextChannelId);
