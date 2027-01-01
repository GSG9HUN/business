namespace MelodiasMario.MobileGateway.Clients.Models;

public sealed class DiscoveryUnavailableException(string code, int statusCode) : Exception(code)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}
