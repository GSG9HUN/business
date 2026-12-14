using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Host.Hosting;
using MelodiasMario.Playback.Host.Owner;
using Microsoft.Extensions.DependencyInjection;

await PlaybackOwnerHost.RunAsync(connection => new OfflineRuntime(connection), CancellationToken.None);

/// <summary>Exercise the owner session, repositories, premium projection and handlers without a Discord login.</summary>
internal sealed class OfflineRuntime(string connection) : IPlaybackRuntime
{
    // No gateway connection is opened, so there is no real shard to disconnect on shutdown.
    private readonly DiscordRuntime _runtime = new(DiscordRuntime.CreateServices(connection)
        .AddSingleton(Moq.Mock.Of<DSharpPlus.Clients.IShardOrchestrator>()));

    public IServiceProvider Services => _runtime.Services;

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        await Services.GetRequiredService<IPlaybackStateRepository>().InvalidateAllAudioEffectsAsync(cancellationToken);
        BotHandlerRegistrar.RegisterHandlers(Services);
    }

    public Task RunWorkersAsync(CancellationToken cancellationToken) =>
        _runtime.RunWorkersAsync(cancellationToken);

    public ValueTask DisposeAsync() => _runtime.DisposeAsync();
}
