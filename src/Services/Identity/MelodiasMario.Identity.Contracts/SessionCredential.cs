namespace MelodiasMario.Identity.Contracts;

/// <summary>One-time ticket or refresh credential sent only in the request body.</summary>
public sealed record SessionCredential(string Value);
