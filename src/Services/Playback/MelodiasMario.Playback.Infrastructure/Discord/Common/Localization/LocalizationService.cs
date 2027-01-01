using System.Text.Json;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Hosting.Logging;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Common.Localization;

/// <summary>
/// Caches bundled translation dictionaries for the languages returned by Identity.
/// </summary>
public class LocalizationService : ILocalizationService
{
    private const string DefaultLanguage = "en";
    private static readonly string TranslationDirectory = Path.Combine(Directory.GetCurrentDirectory(), "localization");
    private readonly IFileSystem _fileSystem;
    private readonly Dictionary<ulong, Dictionary<string, string>> _guildTranslations = new();
    private readonly ILogger<LocalizationService> _logger;
    private readonly object _syncRoot = new();
    private Dictionary<string, string>? _defaultTranslations;

    /// <summary>
    /// Initializes LocalizationService with the supplied dependencies and settings.
    /// </summary>
    /// <param name="logger">The structured logger used at this operation boundary.</param>
    /// <param name="fileSystem">The file system dependency used by this boundary.</param>
    public LocalizationService(ILogger<LocalizationService> logger, IFileSystem fileSystem)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        _logger = logger;
    }

    /// <summary>
    /// Resolves a localized value for the supplied key and formatting arguments.
    /// </summary>
    /// <param name="key">The key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    public string Get(string key, params object[] args)
    {
        return GetTranslation(GetDefaultTranslations(), key, args);
    }

    /// <summary>
    /// Resolves a localized value for the supplied key and formatting arguments.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="key">The key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    public string Get(ulong guildId, string key, params object[] args)
    {
        return GetTranslation(GetGuildTranslations(guildId), key, args);
    }

    internal void ApplyOwnerLanguage(ulong guildId, string language)
    {
        SetGuildTranslations(guildId, language, LoadTranslations(language));
    }

    /// <summary>
    /// Reads and deserializes localization data while reporting file and parse failures.
    /// </summary>
    /// <param name="filePath">The file path supplied for this operation.</param>
    /// <param name="languageCode">The language code supplied for this operation.</param>
    /// <typeparam name = "T">The type of value consumed or produced by the operation.</typeparam>
    /// <returns>The value produced for the supplied operation context.</returns>
    private T? ReadJson<T>(string filePath, string languageCode)
    {
        try
        {
            var json = _fileSystem.ReadAllText(filePath);
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (Exception ex)
        {
            _logger.LocalizationReadFailed(ex, filePath);
            throw new LocalizationException(languageCode, $"Failed to read JSON file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Reads a language dictionary and applies the fallback policy.
    /// </summary>
    /// <param name="languageCode">The language code supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    private Dictionary<string, string> LoadTranslations(string languageCode)
    {
        _logger.LocalizationLoading(languageCode);
        var filePath = Path.Combine(TranslationDirectory, $"{languageCode}.json");

        if (!_fileSystem.FileExists(filePath))
        {
            filePath = Path.Combine(AppContext.BaseDirectory, "localization", $"{languageCode}.json");
        }

        if (!_fileSystem.FileExists(filePath))
        {
            var exception = new FileNotFoundException($"Localization file not found: {filePath}");
            throw new LocalizationException(languageCode, $"Translation file not found: {filePath}", exception);
        }

        var translations = ReadJson<Dictionary<string, string>>(filePath, languageCode) ?? new Dictionary<string, string>();
        _logger.LocalizationLoaded();
        return translations;
    }

    /// <summary>
    /// Returns the cached default dictionary, loading it when first needed.
    /// </summary>
    /// <returns>The value produced for the supplied operation context.</returns>
    private Dictionary<string, string> GetDefaultTranslations()
    {
        lock (_syncRoot)
        {
            if (_defaultTranslations is not null)
            {
                return _defaultTranslations;
            }
        }

        var translations = LoadTranslations(DefaultLanguage);
        lock (_syncRoot)
        {
            _defaultTranslations ??= translations;
            return _defaultTranslations;
        }
    }

    /// <summary>
    /// Returns cached guild translations, using English until Identity supplies a preference.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    private Dictionary<string, string> GetGuildTranslations(ulong guildId)
    {
        lock (_syncRoot)
        {
            if (_guildTranslations.TryGetValue(guildId, out var translations))
            {
                return translations;
            }
        }

        return GetDefaultTranslations();
    }

    /// <summary>
    /// Updates the guild&apos;s language and translation cache under synchronization.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="language">The language supplied for this operation.</param>
    /// <param name="translations">The translations supplied for this operation.</param>
    private void SetGuildTranslations(ulong guildId, string language, Dictionary<string, string> translations)
    {
        lock (_syncRoot)
        {
            _guildTranslations[guildId] = translations;

            if (language == DefaultLanguage)
            {
                _defaultTranslations ??= translations;
            }
        }
    }

    /// <summary>
    /// Resolves a translation with fallback handling and formatting arguments.
    /// </summary>
    /// <param name="translations">The translations supplied for this operation.</param>
    /// <param name="key">The key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    private static string GetTranslation(IReadOnlyDictionary<string, string> translations, string key, object[] args)
    {
        return translations.TryGetValue(key, out var value) ? string.Format(value, args) : key;
    }
}
