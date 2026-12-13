using DC_bot.Interface.Service.Persistence.BotControl;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class CompleteBotCommandUseCase(IBotControlCommandsRepository commands)
{
    public Task ExecuteAsync(string commandId, string resultJson, CancellationToken cancellationToken) =>
        commands.MarkDoneAsync(commandId, resultJson, cancellationToken);
}
