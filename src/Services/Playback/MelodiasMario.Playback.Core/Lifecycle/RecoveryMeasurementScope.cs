namespace MelodiasMario.Playback.Core.Lifecycle;

/// <summary>Associates nested recovery work with a guild until the initiating operation finishes.</summary>
public static class RecoveryMeasurementScope
{
    private static readonly AsyncLocal<Scope?> Current = new();

    /// <summary>Returns the active guild for diagnostics, excluding continuations of a closed operation.</summary>
    public static string? ActiveGuild => Current.Value is { Closed: false } scope ? scope.Guild : null;

    /// <summary>Marks nested recovery operations and ignores continuations after scope disposal.</summary>
    private sealed class Scope(ulong guild, Scope? previous) : IDisposable
    {
        internal readonly string Guild = guild.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal volatile bool Closed;

        /// <inheritdoc />
        public void Dispose()
        {
            Closed = true;
            Current.Value = previous;
        }
    }

    /// <summary>Starts a nested measurement and restores the previous scope on disposal.</summary>
    public static IDisposable ForGuild(ulong guild) => Current.Value = new Scope(guild, Current.Value);
}
