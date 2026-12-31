namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

/// <summary>
/// Recovers interrupted commands without repeating completed operations.
/// </summary>
public sealed class RecoverInterruptedCommandsUseCase(
    IBotControlCommandsRepository commands,
    Func<BotControlCommandRecord, bool> isPlaylistWrite)
{
    /// <summary>
    /// Completes confirmed playlist writes and interrupts remaining commands.
    /// </summary>
    public async Task<int> ExecuteAsync(
        Func<BotControlCommandRecord, CancellationToken, Task> completeReceipt,
        Func<BotControlCommandRecord, CancellationToken, Task> interrupt,
        CancellationToken cancellationToken)
    {
        var started = await commands.GetStartedAsync(cancellationToken);

        foreach (var command in started)
        {
            var committed = command.PlaylistSavedCount.HasValue && isPlaylistWrite(command);

            await (committed ? completeReceipt : interrupt)(command, cancellationToken);
        }

        return started.Count;
    }
}
