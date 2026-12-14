namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Provides the Discord connection and workers governed by the Playback lease.</summary>
public interface IPlaybackRuntime : IAsyncDisposable
{
    IServiceProvider Services
    {
        get;
    }
    Task ConnectAsync(CancellationToken cancellationToken);
    Task RunWorkersAsync(CancellationToken cancellationToken);
}
