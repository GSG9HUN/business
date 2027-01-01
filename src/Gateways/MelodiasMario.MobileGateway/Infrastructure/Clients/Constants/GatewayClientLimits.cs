namespace MelodiasMario.MobileGateway.Clients.Constants;

/// <summary>Sets time and response size limits for calls to service owners.</summary>
internal static class GatewayClientLimits
{
    internal const int MaximumResponseBytes = 16 * 1024 * 1024;
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    internal static readonly TimeSpan DiscoveryTimeout = TimeSpan.FromSeconds(65);
}
