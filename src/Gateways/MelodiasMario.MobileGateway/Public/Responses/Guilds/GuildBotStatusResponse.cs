namespace MelodiasMario.MobileGateway.Public.Responses.Guilds;

/// <summary>
/// Describes the bot's voice connection in the selected guild.
/// </summary>
/// <param name="IsConnectedToVoice">Whether the bot is connected to a voice channel./// </param>
/// <param name="ConnectedVoiceChannelName">The name of the connected voice channel.</param>
/// <param name="ConnectedVoiceUserCount">The number of users in the connected voice channel.</param>
public sealed record GuildBotStatusResponse(bool IsConnectedToVoice, string? ConnectedVoiceChannelName, int ConnectedVoiceUserCount);
