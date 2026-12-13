using DC_bot.BotControl;
using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class RecoverInterruptedCommandsUseCase(IBotControlCommandsRepository commands)
{
    // Do not dispatch Started commands again. Only a committed playlist receipt proves success.
    public async Task<int> ExecuteAsync(
        Func<BotControlCommandRecord, CancellationToken, Task> completeReceipt,
        Func<BotControlCommandRecord, CancellationToken, Task> interrupt,
        CancellationToken cancellationToken)
    {
        var started = await commands.GetStartedAsync(cancellationToken);
        foreach (var command in started)
        {
            var committed = command.PlaylistSavedCount.HasValue
                && command.Type is BotControlCommandTypes.AddSong or BotControlCommandTypes.ImportPlaylist;
            await (committed ? completeReceipt : interrupt)(command, cancellationToken);
        }

        return started.Count;
    }
}
