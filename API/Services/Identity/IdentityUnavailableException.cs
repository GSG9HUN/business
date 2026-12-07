namespace API.Services.Identity;

internal sealed class IdentityUnavailableException(int statusCode) : Exception
{
    internal int StatusCode { get; } = statusCode;
}
