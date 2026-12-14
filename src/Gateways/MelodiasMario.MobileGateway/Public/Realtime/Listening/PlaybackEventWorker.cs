using MelodiasMario.MobileGateway.Realtime.Listening;

namespace MelodiasMario.MobileGateway.Public.Realtime.Listening;

public sealed class PlaybackEventWorker(
    PlaybackSubscriptions subscriptions,
    IServiceScopeFactory scopes,
    ILogger<PlaybackEventWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await subscriptions.WaitAsync(stoppingToken);
            await Parallel.ForEachAsync(subscriptions.Active(),
                new ParallelOptions { CancellationToken = stoppingToken, MaxDegreeOfParallelism = 8 },
                async (cursor, token) =>
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var consumer = scope.ServiceProvider.GetRequiredService<PlaybackEventConsumer>();
                        if (await consumer.DrainAsync(cursor, token))
                        {
                            subscriptions.Wake();
                        }
                    }
                    catch (Exception error) when (!token.IsCancellationRequested)
                    {
                        logger.LogWarning(error, "Retrying playback stream {GuildId} at {Version}.", cursor.GuildId, cursor.Version);
                    }
                });
        }
    }
}
