using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.Models;
using MelodiasMario.Playback.Host.Runtime.BotControl;

namespace MelodiasMario.Playback.Host.Runtime.Abstractions.Service.BotControl;

public interface IBotControlRuntimeResolver
{
    Task<BotControlRuntimeContext?> ResolveAsync(BotControlCommandRecord command, BotControlExecutionContext context,
        CancellationToken cancellationToken);
}
