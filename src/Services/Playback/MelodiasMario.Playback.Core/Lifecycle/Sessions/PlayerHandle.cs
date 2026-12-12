namespace MelodiasMario.Playback.Core.Lifecycle.Sessions;

/// <summary>One opaque reference per binding, even if the SDK returns the same player again.</summary>
public sealed class PlayerHandle(ulong guildId)
{
    public ulong GuildId { get; } = guildId;
}
