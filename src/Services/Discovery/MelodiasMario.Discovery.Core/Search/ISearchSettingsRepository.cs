namespace MelodiasMario.Discovery.Core.Search;

/// <summary>Reads and updates only the personal picker flag. A missing row means disabled.</summary>
public interface ISearchSettingsRepository
{
    Task<bool> GetPickerAsync(ulong userId, CancellationToken cancellationToken);
    Task SetPickerAsync(ulong userId, bool enabled, CancellationToken cancellationToken);
}
