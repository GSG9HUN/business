namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

public interface IPlaybackCommandBridge
{
    Task<BotCommandContract> SubmitAsync(SubmitBotCommand request, CancellationToken cancellationToken);
    Task<BotCommandContract?> StatusAsync(string commandId, ulong userId, CancellationToken cancellationToken);
    Task<PlaybackEventPage> PollAsync(ulong guildId, long? after, CancellationToken cancellationToken);
}
