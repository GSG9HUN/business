using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class ClaimBotCommandUseCase(IBotControlCommandsRepository commands)
{
    public Task<BotControlCommandRecord?> ExecuteAsync(CancellationToken cancellationToken) =>
        commands.ClaimNextPendingAsync(cancellationToken);
}
