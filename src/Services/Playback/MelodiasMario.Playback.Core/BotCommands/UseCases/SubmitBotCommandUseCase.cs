using DC_bot.Interface.Service.Persistence.BotControl;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;

namespace MelodiasMario.Playback.Core.BotCommands.UseCases;

public sealed class SubmitBotCommandUseCase(IBotControlCommandsRepository commands)
{
    public Task<BotControlCommandRecord> ExecuteAsync(
        ulong guildId, ulong userId, string type, string? payloadJson, string? key, CancellationToken cancellationToken)
    {
        if (key is null)
        {
            return commands.EnqueueAsync(guildId, userId, type, payloadJson, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(key) || key.Length > 128 || key.Any(char.IsControl))
        {
            throw new ArgumentException("Invalid command key.", nameof(key));
        }

        return commands.EnqueueOnceAsync(guildId, userId, type, payloadJson, key, cancellationToken);
    }
}
