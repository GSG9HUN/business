using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Registers the dependencies required by the playback view routes.</summary>
public static partial class PlaybackViewEndpoints
{
    /// <summary>Composes queue capture with the same guild-scoped queue reader used for internal queries.</summary>
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<ITrackMetadataDecoder, LavalinkTrackMetadataDecoder>()
            .AddScoped<IQueueSnapshotReader, QueueSnapshotReader>()
            .AddScoped<CaptureQueueUseCase>();
    }
}
