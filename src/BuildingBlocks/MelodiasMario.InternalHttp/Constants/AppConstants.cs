namespace MelodiasMario.InternalHttp.Constants;

/// <summary>Defines the identifier, cardinality and cursor rules shared by HTTP hosts.</summary>
public static class AppConstants
{
    /// <summary>Marks an absent or invalid Discord identifier.</summary>
    public const ulong InvalidId = 0;

    /// <summary>Exactly one value is valid for a single-valued claim or parameter.</summary>
    public const int SingleValueCount = 1;

    /// <summary>Number of values when an optional claim or header is absent.</summary>
    public const int NoValues = 0;

    /// <summary>The initial cursor precedes the first event.</summary>
    public const long MinimumEventCursor = 0;
}
