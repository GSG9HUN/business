using System.Globalization;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>Parses whole seconds, mm:ss or hh:mm:ss without accepting signs, fractions or overflow.</summary>
internal static class PlaybackTimeParser
{
    internal static bool TryParse(string value, bool secondsOnly, out TimeSpan result)
    {
        result = TimeSpan.Zero;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        long total = 0;
        var components = 0;
        foreach (var range in value.AsSpan().Split(':'))
        {
            var part = value.AsSpan()[range];
            if (++components > (secondsOnly ? 1 : 3)
                || part.IsEmpty || part.ContainsAnyExceptInRange('0', '9')
                || !int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                || (components > 1 && number >= 60))
            {
                return false;
            }

            total = total * 60 + number;
            if (total > int.MaxValue)
            {
                return false;
            }
        }

        result = TimeSpan.FromSeconds(total);
        return true;
    }
}
