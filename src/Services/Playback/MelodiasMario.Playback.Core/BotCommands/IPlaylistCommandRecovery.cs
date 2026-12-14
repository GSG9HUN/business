namespace MelodiasMario.Playback.Core.BotCommands;

public interface IPlaylistCommandRecovery
{
    Task<bool> SettleAsync(BotControlCommandRecord command, CancellationToken cancellationToken);
}
