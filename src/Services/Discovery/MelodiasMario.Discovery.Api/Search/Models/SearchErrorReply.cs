namespace MelodiasMario.Discovery.Api.Search.Models;

/// <summary>Search rejection in the format expected by the gateway.</summary>
internal sealed record SearchErrorReply(string ErrorCode, string ErrorMessage);
