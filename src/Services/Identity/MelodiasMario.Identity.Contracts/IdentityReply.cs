using System.Text.Json.Serialization;

namespace MelodiasMario.Identity.Contracts;

/// <summary>Distinguishes an expected null result from an empty or failed transport response.</summary>
public sealed record IdentityReply<T>([property: JsonRequired] T Value);
