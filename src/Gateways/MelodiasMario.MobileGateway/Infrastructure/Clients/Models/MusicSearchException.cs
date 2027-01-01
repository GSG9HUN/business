namespace MelodiasMario.MobileGateway.Clients.Models;

/// <summary>Carries the search error code and HTTP response status.</summary>
public sealed class MusicSearchException(
    string code,
    string message,
    int statusCode = StatusCodes.Status502BadGateway,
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
