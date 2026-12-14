using DC_bot.Interface.Service.Persistence.Playback;
using DC_bot.Startup;
using MelodiasMario.Playback.Host.Owner;
using Microsoft.Extensions.DependencyInjection;

await PlaybackOwnerHost.RunAsync(connection => new OfflineRuntime(connection), CancellationToken.None);

/// <summary>Exercise the owner session, repositories, premium projection and handlers without a Discord login.</summary>
internal sealed class OfflineRuntime(string connection) : IPlaybackRuntime
{
    private readonly DiscordRuntime _runtime = new(connection);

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
