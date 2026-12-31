using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;
using MelodiasMario.Playback.Host.Owner;
using MelodiasMario.Playback.Host.Runtime;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Hosting;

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
        cancellationToken.ThrowIfCancellationRequested();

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
        var sync = Services.GetRequiredService<GuildMembershipWorker>().RunAsync(lifetime.Token);

        await Task.WhenAny(commands, scan, sync);
        await lifetime.CancelAsync();
        await Task.WhenAll(commands, scan, sync);

        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("A Playback worker terminated unexpectedly.");
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();
}
