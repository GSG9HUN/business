namespace MelodiasMario.MobileGateway.Features.Queue;

/// <summary>Shares the authenticated queue route between the active API and the gateway.</summary>
public static class QueueSnapshotEndpoints
{
    public static RouteGroupBuilder MapQueueSnapshot<TGuildFilter>(this RouteGroupBuilder group, Delegate read)
        where TGuildFilter : IEndpointFilter
    {
        var queue = group.MapGroup("/guilds/{guildId}/queue")
            .RequireAuthorization()
            .AddEndpointFilter<TGuildFilter>();
        queue.MapGet("", read);
        return queue;
    }
}
