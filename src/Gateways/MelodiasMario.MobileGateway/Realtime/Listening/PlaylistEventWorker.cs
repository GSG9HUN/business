using MelodiasMario.MobileGateway.Public.Realtime.Listening;

namespace MelodiasMario.MobileGateway.Realtime.Listening;

/// <summary>
/// Worker that periodically drains playlist events for all active guilds and publishes them to the mobile gateway.
/// </summary>
/// <param name="subscriptions">The playback subscriptions.</param>
/// <param name="scopes">The service scope factory.</param>
/// <param name="logger">The logger.</param>
public sealed class PlaylistEventWorker(
    PlaybackSubscriptions subscriptions,
    IServiceScopeFactory scopes,
    ILogger<PlaylistEventWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);
    private const int MaxConcurrentGuilds = 8;
    private const int MaxPagesPerSweep = 4;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        var options = new ParallelOptions
        {
            CancellationToken = stoppingToken,
            MaxDegreeOfParallelism = MaxConcurrentGuilds
        };

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await Parallel.ForEachAsync(subscriptions.Active(), options, async (cursor, ct) =>
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var consumer = scope.ServiceProvider.GetRequiredService<PlaylistEventConsumer>();

                    for (var page = 0; page < MaxPagesPerSweep; page++)
                    {
                        if (!await consumer.DrainAsync(cursor, ct))
                        {
                            break;
                        }
                    }
                }
                catch (Exception error) when (!ct.IsCancellationRequested)
                {
                    logger.LogWarning(error, "Playlist sync failed for guild {GuildId}", cursor.GuildId);
                }
            });
        }
    }
}
