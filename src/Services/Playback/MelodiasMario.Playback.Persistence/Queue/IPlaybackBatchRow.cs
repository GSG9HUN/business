namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Scalar columns used by the playback queries against the active EF model.</summary>
public interface IPlaybackBatchRow
{
    long Id
    {
        get;
    }
    ulong GuildId
    {
        get;
    }
    DateTimeOffset CreatedAtUtc
    {
        get;
    }
    DateTimeOffset? CompletedAtUtc
    {
        get;
    }
}
