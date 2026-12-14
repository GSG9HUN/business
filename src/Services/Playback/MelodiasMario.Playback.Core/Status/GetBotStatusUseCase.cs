namespace MelodiasMario.Playback.Core.Status;

public sealed class GetBotStatusUseCase(IGuildStatusReader status)
{
    public async Task<GuildBotStatusRecord?> ExecuteAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var statuses = await status.GetByGuildIdsAsync([guildId], cancellationToken);
        return statuses.GetValueOrDefault(guildId);
    }
}
