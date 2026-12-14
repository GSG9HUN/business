using DC_bot.Interface.Service.BotControl.Models;
using DC_bot.Interface.Service.Persistence.Models.BotControlCommand;
using DC_bot.Service.BotControl;

namespace DC_bot.Interface.Service.BotControl;

public interface IBotControlRuntimeResolver
{
    Task<BotControlRuntimeContext?> ResolveAsync(BotControlCommandRecord command, BotControlExecutionContext context,
        CancellationToken cancellationToken);
}
