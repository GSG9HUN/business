using DC_bot.Interface.Service.Persistence.GuildBotStatus;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Security;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Holds the owner session through shutdown of HTTP, Discord, recovery and the durable worker.</summary>
public static class PlaybackOwnerHost
{
    public static Task RunAsync(Func<string, IPlaybackRuntime> createRuntime, CancellationToken ct) =>
        RunAsync(WebApplication.CreateBuilder(), createRuntime, ct);

    internal static async Task RunAsync(WebApplicationBuilder builder, Func<string, IPlaybackRuntime> createRuntime, CancellationToken ct)
    {
        var config = builder.Configuration;
        if (!config.GetValue<bool>("IdentityOwner:Enabled") || !config.GetValue<bool>("DiscoveryOwner:RemoteEnabled")
            || !config.GetValue<bool>("PlaylistOwner:RemoteEnabled"))
        {
            throw new InvalidOperationException("Playback requires remote Identity, Discovery and Playlists owners.");
        }

        var authenticated = InternalRequestAuthentication.Register(builder.Services, config);
        PlaybackCommandEndpoints.Register(builder.Services, config, authenticated);
        var connection = config.GetConnectionString("Playback")!;
        await using var lease = await PlaybackLease.AcquireAsync(connection, ct);
        await using var runtime = createRuntime(connection);
        var services = runtime.Services;
        builder.Services.AddSingleton(services.GetRequiredService<IPlaybackView>());
        builder.Services.AddSingleton<IQueueView>(services.GetRequiredService<IQueueRepository>());
        builder.Services.AddSingleton<IGuildStatusReader>(services.GetRequiredService<IGuildBotStatusRepository>());
        builder.Services.AddSingleton<IGuildSettingsReader>(services.GetRequiredService<GetGuildSettingsUseCase>());
        builder.Services.AddHealthChecks();
        await using var app = builder.Build();
        InternalRequestAuthentication.Map(app);
        PlaybackCommandEndpoints.Map(app);
        PlaybackViewEndpoints.Map(app);
        app.MapHealthChecks("/health/live");
        app.MapHealthChecks("/health/ready");

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(ct, app.Lifetime.ApplicationStopping);
        var token = lifetime.Token;
        using var projection = new PremiumProjection(connection, config, app.Logger);
        var monitor = WatchLeaseAsync(lease, lifetime);
        var workers = Task.CompletedTask;
        var refresh = Task.CompletedTask;
        try
        {
            await projection.RefreshAsync(token);
            await runtime.ConnectAsync(token).WaitAsync(TimeSpan.FromSeconds(90), token);
            token.ThrowIfCancellationRequested();
            workers = runtime.RunWorkersAsync(token);
            refresh = projection.RunAsync(token);
            await app.StartAsync(token);
            await Task.WhenAny(workers, monitor, refresh);
        }
        finally
        {
            await lifetime.CancelAsync();
            try
            {
                await app.StopAsync(CancellationToken.None);
            }
            finally
            {
                try
                {
                    await Task.WhenAll(workers, monitor, refresh);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    // Host shutdown cancels the command poll, recovery timer and owner heartbeat.
                }
            }
        }
    }

    private static async Task WatchLeaseAsync(PlaybackLease lease, CancellationTokenSource lifetime)
    {
        try
        {
            await lease.WatchAsync(lifetime.Token);
        }
        finally
        {
            await lifetime.CancelAsync();
        }
    }
}
