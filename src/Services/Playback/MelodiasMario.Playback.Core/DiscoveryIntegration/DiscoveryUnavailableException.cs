namespace MelodiasMario.Playback.Core.DiscoveryIntegration;

/// <summary>Safe provider failure for the public adapter. No source or credential is carried.</summary>
public sealed class DiscoveryUnavailableException(string code, int statusCode) : Exception(code)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}
