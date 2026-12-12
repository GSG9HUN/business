namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

/// <summary>Converts the application's integer EQ scale using the requested curve (4^(x/12) - 1) / 3.</summary>
public static class EqualizerGainConverter
{

    /// <summary>Maximum whole-decibel editor setting and positive exponent scale.</summary>
    private const int MaximumDecibels = 12;

    /// <summary>Minimum whole-decibel editor setting on the symmetric scale.</summary>
    private const int MinimumDecibels = -MaximumDecibels;

    /// <summary>Smallest native gain accepted by the converter.</summary>
    private const float MinimumLavalinkGain = -0.25f;

    /// <summary>Largest native gain accepted by the converter.</summary>
    private const float MaximumLavalinkGain = 1f;

    /// <summary>Exponential base of the requested editor control curve.</summary>
    private const double CurveBase = 4d;

    /// <summary>Normalizes the curve so the maximum editor setting maps to a gain of one.</summary>
    private const double CurveDivisor = CurveBase - 1d;

    /// <summary>Converts a whole-decibel setting in [-12, 12] to a valid Lavalink gain without rounding the wire value.</summary>
    /// <param name="decibels">Whole-number value on the application's dB-labelled EQ scale.</param>
    /// <returns>The Lavalink gain (4^(x/12) - 1) / 3, spanning the complete [-0.25, 1] range.</returns>
    public static float ToLavalinkGain(int decibels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(decibels, MinimumDecibels);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decibels, MaximumDecibels);
        return (float)((Math.Pow(CurveBase, decibels / (double)MaximumDecibels) - 1d) / CurveDivisor);
    }

    /// <summary>Rounds a valid Lavalink gain to the nearest editor decibel and clamps legacy values to [-12, 12].</summary>
    /// <param name="lavalinkGain">Finite gain in [-0.25, 1]; full mute maps to the editor's minimum.</param>
    /// <returns>The nearest whole decibel; midpoint values round away from zero.</returns>
    public static int ToDecibels(float lavalinkGain)
    {

        if (!float.IsFinite(lavalinkGain)
            || lavalinkGain is < MinimumLavalinkGain or > MaximumLavalinkGain)
        {
            throw new ArgumentOutOfRangeException(nameof(lavalinkGain));
        }

        var decibels = MaximumDecibels * Math.Log(CurveDivisor * lavalinkGain + 1d) / Math.Log(CurveBase);
        return (int)Math.Round(Math.Clamp(decibels, MinimumDecibels, MaximumDecibels), MidpointRounding.AwayFromZero);
    }
}
