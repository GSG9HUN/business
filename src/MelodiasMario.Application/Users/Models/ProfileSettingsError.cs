namespace MelodiasMario.Application.Users.Models;

/// <summary>Identifies settings validation failure without depending on HTTP error codes.</summary>
public enum ProfileSettingsError
{
    /// <summary>The patch is valid.</summary>
    None,

    /// <summary>The supplied theme is unsupported.</summary>
    InvalidTheme,

    /// <summary>The supplied language is unsupported.</summary>
    InvalidLanguage
}
