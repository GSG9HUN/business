using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Status;
using MelodiasMario.Playback.Core.Views;
using MelodiasMario.Playback.Host.BotCommands;
using MelodiasMario.Playback.Host.Constants;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Security;
using MelodiasMario.Playback.Infrastructure.Clients;
using MelodiasMario.Playback.Persistence.MusicSettings;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Holds the owner session through shutdown of HTTP, Discord, recovery and the durable worker.</summary>
public static class PlaybackOwnerHost
{
    private static readonly TimeSpan RuntimeConnectTimeout = TimeSpan.FromSeconds(90);

    /// <summary>Builds and runs the HTTP and Discord owner under the same lease.</summary>
    public static Task RunAsync(Func<string, IPlaybackRuntime> createRuntime, CancellationToken ct) =>
        RunAsync(WebApplication.CreateBuilder(), createRuntime, ct);

    /// <summary>Starts the owner only after the lease and initial grant snapshot have been acquired.</summary>
    internal static async Task RunAsync(
        WebApplicationBuilder builder,
        Func<string, IPlaybackRuntime> createRuntime,
        CancellationToken ct
    )
    {
        var config = builder.Configuration;
        InternalRequestAuthentication.Register(builder.Services, config);
        PlaybackCommandEndpoints.Register(builder.Services, config);
        PlaybackViewEndpoints.Register(builder.Services);
        var connection = config.GetConnectionString(PlaybackConfiguration.ConnectionName)!;

        await using var lease = await PlaybackLease.AcquireAsync(connection, ct);
        await using var runtime = createRuntime(connection);

        var services = runtime.Services;

        if (services.GetService<NodeOwnership>() is { } ownership)
        {
            ownership.Lease = lease;
        }

        builder.Services.AddSingleton(services.GetRequiredService<IPlaybackView>());
        builder.Services.AddSingleton<IQueueView>(services.GetRequiredService<IQueueRepository>());
        builder.Services.AddSingleton<IGuildStatusReader>(services.GetRequiredService<IGuildBotStatusRepository>());
        builder.Services.AddSingleton<IGuildSettingsReader>(services.GetRequiredService<GetGuildSettingsUseCase>());
        IdentityGrantSource.Register(builder.Services, config);
        builder.Services.AddSingleton<IPremiumGrantRepository>(new PremiumGrantRepository(connection))
            .AddSingleton<RefreshPremiumGrantsUseCase>()
            .AddHealthChecks();

        await using var app = builder.Build();

        InternalRequestAuthentication.Map(app);
        PlaybackCommandEndpoints.Map(app);
        PlaybackViewEndpoints.Map(app);

        app.MapHealthChecks(InternalHttpDefaults.LivenessPath);
        app.MapHealthChecks(InternalHttpDefaults.ReadinessPath);

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(ct, app.Lifetime.ApplicationStopping);
        var token = lifetime.Token;
        var projection = new PremiumProjection(app.Services.GetRequiredService<RefreshPremiumGrantsUseCase>(), app.Logger);

        var monitor = WatchLeaseAsync(lease, lifetime);
        var workers = Task.CompletedTask;
        var refresh = Task.CompletedTask;

        try
        {
            await projection.RefreshAsync(token);
            await runtime.ConnectAsync(token).WaitAsync(RuntimeConnectTimeout, token);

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

    /// <summary>Stops both hosts if the owner connection loses readiness.</summary>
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
