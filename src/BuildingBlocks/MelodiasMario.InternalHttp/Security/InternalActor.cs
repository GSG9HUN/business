namespace MelodiasMario.InternalHttp.Security;

/// <summary>Delegated identity, never proof of current guild membership or resource permission.</summary>
public sealed record InternalActor(ulong UserId, ulong GuildId);
