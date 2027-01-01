using MelodiasMario.Playback.Core.MusicSettings.UseCases;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Schedules grant refreshes during the owner's lifetime.</summary>
internal sealed class PremiumProjection(RefreshPremiumGrantsUseCase refreshGrants, ILogger logger)
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(15);

    /// <summary>Lets startup failures stop the host before connecting to Discord.</summary>
    internal Task RefreshAsync(CancellationToken cancellationToken) => refreshGrants.ExecuteAsync(cancellationToken);

    /// <summary>Retries periodic failures on the next tick without extending previously issued grants.</summary>
    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(RefreshInterval);

        while (await timer.WaitForNextTickAsync(cancellationToken))
        {
            try
            {
                await RefreshAsync(cancellationToken);
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    "Premium refresh failed ({Failure}). Previous grants expire within one minute.",
                    error.GetType().Name
                );
            }
        }
    }
}
