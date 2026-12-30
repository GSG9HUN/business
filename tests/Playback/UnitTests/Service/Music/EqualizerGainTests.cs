using System.Text.Json;
using MelodiasMario.Playback.Core.AudioEffects.Internal;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class EqualizerGainTests
{
    [Fact]
    public void AllEditorStepsSurviveNativeConversionAndTaggedStorage()
    {
        for (var step = -24; step <= 24; step++)
        {
            var value = step / 2d;
            var gain = EqualizerGainConverter.ToLavalinkGain(value);
            Assert.Equal(value, EqualizerGainConverter.ToDecibels(gain));
            var wire = JsonSerializer.Serialize(new
            {
                equalizer = new[] { new { band = 0, gain } }
            });
            var stored = AudioEffectsStorageCodec.NormalizeDecibels(wire);
            using var json = JsonDocument.Parse(stored);
            Assert.Equal(value, json.RootElement.GetProperty("equalizer")[0].GetProperty("gainDb").GetDouble());
            Assert.Equal(stored, AudioEffectsStorageCodec.NormalizeDecibels(AudioEffectsStorageCodec.ToLavalinkFilters(stored)));
        }
    }

    [Theory]
    [InlineData(0.25)]
    [InlineData(-12.5)]
    [InlineData(12.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void RejectsValuesOutsideTheEditorScale(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EqualizerGainConverter.ToLavalinkGain(value));
    }
}
