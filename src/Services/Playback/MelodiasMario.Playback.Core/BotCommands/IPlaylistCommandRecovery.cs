using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace DC_bot.Repositories.Playlists.Remote;

public interface IPlaylistCommandRecovery
{
    Task<bool> SettleAsync(BotControlCommandRecord command, CancellationToken cancellationToken);
}
