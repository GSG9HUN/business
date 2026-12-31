using Microsoft.AspNetCore.Http;

namespace MelodiasMario.InternalHttp.Clients;

/// <summary>Optional client correlation metadata. Never used for access control or idempotency.</summary>
public static class OperationHeader
{
    /// <summary>Header sent by mobile clients and forwarded by service callers.</summary>
    public const string Name = "X-Operation-Id";

    /// <summary>Only a single nonempty UUID can identify a request. Invalid metadata is ignored.</summary>
    public static string? Read(HttpContext? context)
    {
        if (context is null
            || !context.Request.Headers.TryGetValue(Name, out var values)
            || values.Count != 1
            || !Guid.TryParseExact(values[0], "D", out var operationId)
            || operationId == Guid.Empty)
        {
            return null;
        }

        return operationId.ToString("D");
    }
}
