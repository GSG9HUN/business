namespace MelodiasMario.Discovery.Core.Search.UseCases;

/// <summary>Read the current opt-in when no change is requested. A write acknowledges the committed value.</summary>
public sealed class ConfigureSearchPickerUseCase(ISearchSettingsRepository searchSettingsRepository)
{
    public async Task<bool> ExecuteAsync(ulong userId, bool? enabled, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfZero(userId);

        if (enabled is not bool change)
        {
            return await searchSettingsRepository.GetPickerAsync(userId, cancellationToken);
        }

        await searchSettingsRepository.SetPickerAsync(userId, change, cancellationToken);
        return change;
    }
}
