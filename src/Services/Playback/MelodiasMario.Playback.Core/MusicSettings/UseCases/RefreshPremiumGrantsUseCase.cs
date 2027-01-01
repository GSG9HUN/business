namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

/// <summary>Refreshes queue entitlements only after successfully reading the complete Identity snapshot.</summary>
public sealed class RefreshPremiumGrantsUseCase(IPremiumGrantSource grantSource, IPremiumGrantRepository grantRepository)
{
    /// <summary>Preserves the previous expiring grants if the Identity request fails.</summary>
    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var snapshot = await grantSource.ReadAsync(cancellationToken);
        await grantRepository.ApplyAsync(snapshot, cancellationToken);
    }
}
