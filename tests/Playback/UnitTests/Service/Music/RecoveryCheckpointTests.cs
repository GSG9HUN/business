using MelodiasMario.Playback.Core.AudioEffects.Internal;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryCheckpointTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(75)]
    [InlineData(200)]
    public async Task NewStoreRestoresTaggedEqualizerAndVolumeExactlyOnce(int percent)
    {
        var codec = new LavalinkFilterMapper();
        var original = codec.Deserialize("""{"equalizer":[{"band":1,"gain":0.25}]}""");
        var persisted = codec.Serialize(original);
        var restored = codec.Deserialize(AudioEffectsStorageCodec.ToLavalinkFilters(persisted));
        var store = new PlaybackSessionStore<PlaybackFilterState>(Mock.Of<MelodiasMario.Playback.Core.Lifecycle.IPlaybackTransport>());
        var handle = new PlayerHandle(7);
        await store.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(handle),
            async candidate =>
            {
                await store.LoadAudioOnceAsync(candidate, () => Task.FromResult<(float?, PlaybackFilterState?)>((percent / 100f, restored)));
                await store.LoadAudioOnceAsync(candidate, () => throw new InvalidOperationException());
            }, (_, _) => throw new InvalidOperationException());

        Assert.Equal(percent / 100f, store.GetConfirmedVolume(7));
        Assert.Equal(persisted, codec.Serialize(store.GetConfirmedFilters(7)!));
        Assert.Contains("\"gainDb\":5", persisted);
    }
}
