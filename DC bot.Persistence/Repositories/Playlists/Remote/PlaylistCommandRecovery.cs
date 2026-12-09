using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using MelodiasMario.Playlists.Contracts.Catalog;

namespace DC_bot.Repositories.Playlists.Remote;

public interface IPlaylistCommandRecovery
{
    Task<bool> SettleAsync(BotControlCommandRecord command, CancellationToken cancellationToken);
}

internal sealed class PlaylistCommandRecovery(PlaylistTransport transport) : IPlaylistCommandRecovery
{
    public async Task<bool> SettleAsync(BotControlCommandRecord command, CancellationToken cancellationToken)
    {
        using var delegation = PlaylistDelegation.MobileRequest(command.UserId, command.GuildId);
        var request = new SettleCommandRequest(command.CommandId, command.Type);
        var reply = await transport.RequiredAsync<SettleCommandReply>(command.GuildId, HttpMethod.Post, "/settle", request, cancellationToken);
        return reply.Committed;
    }
}
