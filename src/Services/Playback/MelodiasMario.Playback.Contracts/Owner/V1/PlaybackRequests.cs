namespace MelodiasMario.Playback.Contracts.Owner.V1;

public sealed record RepeatRequest(ulong GuildId, ulong UserId, string? Mode);
public sealed record QueueSelection(ulong GuildId, long[] Ids);
public sealed record PresenceSelection(ulong[] GuildIds);
public sealed record GuildView<T>(ulong GuildId, T Data);
