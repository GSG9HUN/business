using System.Threading.RateLimiting;
using MelodiasMario.Application.Search.Constants;

namespace API.Services.MusicSearch;

/// <summary>
/// Owns per-provider fixed-window rate limiters for upstream search requests.
/// </summary>
public sealed class MusicSearchQuota : IDisposable
{
    private const int ProviderPermitLimit = 120;
    private const int ProviderWindowMinutes = 1;
    private const int NoQueuedPermits = 0;
    private const int RateLimitedStatusCode = 429;
    private const int RetryAfterSeconds = 60;
    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(
        provider => RateLimitPartition.GetFixedWindowLimiter(
            provider,
            providerPartition => new FixedWindowRateLimiterOptions
            {
                PermitLimit = ProviderPermitLimit,
                Window = TimeSpan.FromMinutes(ProviderWindowMinutes),
                QueueLimit = NoQueuedPermits
            }
        )
    );

    /// <summary>
    /// Acquires one provider request permit or throws a rate-limit error with a retry delay.
    /// </summary>
    /// <param name="provider">The provider value for this operation.</param>
    public void Acquire(string provider)
    {
        using var lease = _limiter.AttemptAcquire(provider);

        if (!lease.IsAcquired)
        {
            throw new MusicSearchException(
                MusicSearchConstants.ProviderRateLimited,
                "The provider search budget is exhausted. Retry later.",
                RateLimitedStatusCode,
                RetryAfterSeconds
            );
        }
    }

    /// <summary>
    /// Releases the owned provider rate-limiter partitions.
    /// </summary>
    public void Dispose() => _limiter.Dispose();
}
