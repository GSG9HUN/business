using MelodiasMario.InternalHttp.Clients;

namespace MelodiasMario.MobileGateway.Handlers.Status;

public static class StatusHandler
{
    public static async Task<IResult> ExecuteAsync(PlaybackServiceClient client, CancellationToken ct) =>
        await client.ProbeAsync(ct) == InternalCallStatus.Success
            ? TypedResults.Ok(200)
            : TypedResults.Problem("Database connection failed.", statusCode: 503);
}
