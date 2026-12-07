namespace MelodiasMario.Identity.Contracts;

/// <summary>Discord callback values sent only in the request body.</summary>
public sealed record LoginCallback(string Code, string State);
