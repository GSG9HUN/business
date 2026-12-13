namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Adapter for the SDK composition root while legacy projects are being retired.</summary>
public interface IPlaybackRuntime : IAsyncDisposable
{
    IServiceProvider Services
    {
        get;
    }
    Task ConnectAsync(CancellationToken cancellationToken);
    Task RunWorkersAsync(CancellationToken cancellationToken);
}
