namespace MelodiasMario.InternalHttp.Security;

/// <summary>
/// Represents a delegated user and guild identity, not proof of membership or resource permission.
/// </summary>
public sealed record InternalActor(ulong UserId, ulong GuildId);
