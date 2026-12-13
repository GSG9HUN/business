namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Guild navigation mapped to the host's existing guild row.</summary>
public interface IQueueGuild
{
    ulong GuildId
    {
        get;
    }
}
