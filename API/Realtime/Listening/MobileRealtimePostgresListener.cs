using Microsoft.Extensions.Options;
using Npgsql;

namespace API.Realtime.Listening;

/// <summary>
/// Listens for PostgreSQL change notifications and wakes the durable poller with reconnect handling.
/// </summary>
/// <param name="options">The typed configuration for the dedicated PostgreSQL connection.</param>
/// <param name="subscriptions">The active guild poller.</param>
/// <param name="logger">The logger for lifecycle and failure diagnostics.</param>
public sealed class MobileRealtimePostgresListener(
    IOptions<PostgresRealtimeOptions> options,
    PlaybackSubscriptions subscriptions,
    ILogger<MobileRealtimePostgresListener> logger) : BackgroundService
{
    private const string BotControlCommandUpdatesChannel = "bot_control_command_updates";
    private const string PlaybackStateUpdatesChannel = "playback_state_updates";
    private const string QueueUpdatesChannel = "queue_updates";
    private const string GuildBotStatusUpdatesChannel = "guild_bot_status_updates";
    private static readonly string[] ListenedChannels = [BotControlCommandUpdatesChannel, PlaybackStateUpdatesChannel, QueueUpdatesChannel, GuildBotStatusUpdatesChannel];

    /// <summary>
    /// Runs the PostgreSQL listener until shutdown and retries failed connections after a delay.
    /// </summary>
    /// <param name="stoppingToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenUntilDisconnectedAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Mobile realtime Postgres listener disconnected. Reconnecting shortly.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

    }

    /// <summary>
    /// Opens a dedicated PostgreSQL connection, subscribes to update channels, and dispatches notifications.
    /// </summary>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    private async Task ListenUntilDisconnectedAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(options.Value.ConnectionString);
        connection.Notification += (_, _) => subscriptions.Wake();
        await connection.OpenAsync(cancellationToken);
        foreach (var channel in ListenedChannels)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"LISTEN {channel};";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        subscriptions.Wake();
        while (!cancellationToken.IsCancellationRequested)
        {
            await connection.WaitAsync(cancellationToken);
        }
    }
}
