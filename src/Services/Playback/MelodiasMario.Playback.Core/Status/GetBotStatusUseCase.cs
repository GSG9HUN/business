using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using DC_bot.Interface.Service.Persistence.Models.GuildBotStatus;

namespace MelodiasMario.Playback.Core.Status;

public sealed class GetBotStatusUseCase(IGuildBotStatusRepository status)
{
    public async Task<GuildBotStatusRecord?> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var statuses = await status.GetByGuildIdsAsync([guildId], cancellationToken);
        return statuses.GetValueOrDefault(guildId);
    }
}
