using DC_bot.Configuration;
using DC_bot.Interface.Service.BotControl;
using DC_bot.Interface.Service.Persistence.Playback;
using DC_bot.Service;
using DC_bot.Service.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Owner;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DC_bot.Startup;

/// <summary>The owner uses a pre-migrated database and keeps all SDK objects in one provider.</summary>
internal sealed class DiscordRuntime : IPlaybackRuntime
{
    private readonly ServiceProvider _services;

    public DiscordRuntime(string connection, IConfiguration? configuration = null)
        : this(CreateServices(connection, configuration))
    {
    }

    internal DiscordRuntime(IServiceCollection services)
    {
        _services = services.BuildServiceProvider();
    }

    internal static IServiceCollection CreateServices(string connection, IConfiguration? configuration = null)
    {
        var settings = BotConfigurationLoader.LoadFromEnvironment(Console.Error, connection)
            ?? throw new InvalidOperationException("Missing Discord or Lavalink settings.");
        var config = configuration ?? new ConfigurationBuilder().AddEnvironmentVariables().Build();
        return OwnerRuntimeRegistration.Register(settings.BotSettings, settings.LavalinkSettings, connection, config);
    }

    public IServiceProvider Services => _services;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        _ = Services.GetRequiredService<IOptions<PlaybackLifecycleOptions>>().Value;
        await Services.GetRequiredService<IPlaybackStateRepository>().InvalidateAllAudioEffectsAsync(cancellationToken);
        BotHandlerRegistrar.RegisterHandlers(Services);
        await Services.GetRequiredService<BotService>().ConnectAsync(cancellationToken);
    }

    public async Task RunWorkersAsync(CancellationToken cancellationToken)
    {
        var worker = Services.GetRequiredService<IBotControlWorker>();
        var recovery = Services.GetRequiredService<PlaybackRecoveryWorker>();
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var commands = worker.RunAsync(lifetime.Token);
        var scan = recovery.RunAsync(lifetime.Token);
        await Task.WhenAny(commands, scan);
        await lifetime.CancelAsync();
        await Task.WhenAll(commands, scan);
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("A Playback worker terminated unexpectedly.");
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
