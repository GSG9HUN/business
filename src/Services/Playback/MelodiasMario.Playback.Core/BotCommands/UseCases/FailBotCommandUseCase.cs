using DC_bot.Interface.Service.Persistence.BotControl;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class FailBotCommandUseCase(IBotControlCommandsRepository commands)
{
    public Task ExecuteAsync(string commandId, string message, string resultJson, CancellationToken cancellationToken) =>
        commands.MarkFailedAsync(commandId, message, resultJson, cancellationToken);
}
