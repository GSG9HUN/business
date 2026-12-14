namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class ClaimBotCommandUseCase(IBotControlCommandsRepository commands)
{
    public Task<BotControlCommandRecord?> ExecuteAsync(CancellationToken cancellationToken) =>
        commands.ClaimNextPendingAsync(cancellationToken);
}
