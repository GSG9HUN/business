namespace MelodiasMario.Playback.Host.Discord.Common.Localization;

/// <summary>
/// Defines the file system boundary so callers are independent of its concrete implementation.
/// </summary>
public interface IFileSystem
{

    /// <summary>
    /// Checks whether the supplied file path exists.
    /// </summary>
    /// <param name="path">The path supplied for this operation.</param>
    /// <returns>Whether the requested check or operation succeeded.</returns>
    bool FileExists(string path);

    /// <summary>
    /// Reads complete file text through the file-system boundary.
    /// </summary>
    /// <param name="path">The path supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    string ReadAllText(string path);
}
