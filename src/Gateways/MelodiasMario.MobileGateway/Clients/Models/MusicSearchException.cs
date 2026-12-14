namespace MelodiasMario.MobileGateway.Clients.Models;

public sealed class MusicSearchException(
    string code,
    string message,
    int statusCode = 502,
    int? retryAfterSeconds = null) : Exception(message)
{
    public string Code { get; } = code;

    public int StatusCode { get; } = statusCode;

    public int? RetryAfterSeconds { get; } = retryAfterSeconds;
}

public sealed class MusicSearchOptions
{
    public Dictionary<string, Provider> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public sealed class Provider
    {
        public bool CanEnqueue
        {
            get; set;
        }
    }
}
