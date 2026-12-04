namespace MelodiasMario.InternalHttp.Clients;

public enum InternalCallStatus
{
    Success,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Unavailable,
    Timeout,
    UnexpectedResponse
}
