using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class GetBotCommandStatusUseCase(IBotControlCommandsRepository commands)
{
    public async Task<BotControlCommandRecord?> ExecuteAsync(string commandId, ulong userId, CancellationToken cancellationToken)
    {
        var command = await commands.GetByCommandIdAsync(commandId, cancellationToken);
        if (command is not null && command.UserId != userId)
        {
            throw new CommandAccessDeniedException();
        }

        return command;
    }
}
