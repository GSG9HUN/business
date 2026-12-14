namespace MelodiasMario.Playback.Host.Discord.Common.Localization;

/// <summary>
/// Implements the file-system boundary using local directories and text files.
/// </summary>
public sealed class PhysicalFileSystem : IFileSystem
{

    /// <summary>
    /// Checks whether the supplied file path exists.
    /// </summary>
    /// <param name="path">The path supplied for this operation.</param>
    /// <returns>Whether the requested check or operation succeeded.</returns>
    public bool FileExists(string path)
    {
        return File.Exists(path);
    }

    /// <summary>
    /// Reads complete file text through the file-system boundary.
    /// </summary>
    /// <param name="path">The path supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    public string ReadAllText(string path)
    {
        return File.ReadAllText(path);
    }
}
