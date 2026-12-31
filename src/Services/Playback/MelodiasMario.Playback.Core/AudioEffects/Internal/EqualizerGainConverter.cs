namespace MelodiasMario.Playback.Core.AudioEffects.Internal;

/// <summary>Maps half-decibel editor values to native gains without rounding the wire gain.</summary>
public static class EqualizerGainConverter
{
    private const int MaximumDecibels = 12;
    private const double StepsPerDecibel = 2d;
    private const double CurveBase = 4d;
    private const double CurveDivisor = CurveBase - 1d;

    /// <summary>Accepts the 49 finite editor settings from -12 through +12 dB.</summary>
    public static bool IsValidDecibelValue(double decibels) =>
        decibels is >= -MaximumDecibels and <= MaximumDecibels &&
        double.IsInteger(decibels * StepsPerDecibel);

    /// <summary>Uses the existing exponential curve, including its native endpoints -0.25 and 1.</summary>
    public static float ToLavalinkGain(double decibels)
    {
        if (!IsValidDecibelValue(decibels))
        {
            throw new ArgumentOutOfRangeException(nameof(decibels));
        }

        return (float)((Math.Pow(CurveBase, decibels / MaximumDecibels) - 1d) / CurveDivisor);
    }

    /// <summary>Quantizes a native gain to the nearest half dB. Midpoints round away from zero.</summary>
    public static double ToDecibels(float lavalinkGain)
    {
        if (!float.IsFinite(lavalinkGain) || lavalinkGain is < -0.25f or > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(lavalinkGain));
        }

        var decibels = MaximumDecibels * Math.Log(CurveDivisor * lavalinkGain + 1d) / Math.Log(CurveBase);
        var steps = Math.Round(decibels * StepsPerDecibel, MidpointRounding.AwayFromZero);
        return steps == 0 ? 0 : steps / StepsPerDecibel;
    }
}
