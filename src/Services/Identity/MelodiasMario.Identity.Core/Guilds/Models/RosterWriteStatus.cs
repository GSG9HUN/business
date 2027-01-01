namespace MelodiasMario.Identity.Core.Guilds.Models;

/// <summary>Distinguishes invalid input from a superseded installation generation.</summary>
public enum RosterWriteStatus
{
    /// <summary>The generation was consumed and the roster reconciled.</summary>
    Applied,

    /// <summary>The requested change cannot describe a valid roster.</summary>
    Invalid,

    /// <summary>A newer generation has already superseded the requested change.</summary>
    Superseded
}
