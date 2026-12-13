using System.Collections.Concurrent;

namespace MelodiasMario.Playback.Core.Playback.Internal;

/// <summary>One vote per live listener within a guild generation and playback attempt.</summary>
public sealed class SkipVoting
{
    private readonly ConcurrentDictionary<ulong, VoteState> _votes = new();

    /// <summary>Holds votes for exactly one ready attempt; the monitor protects maintenance reads.</summary>
    private sealed class VoteState(long generation, Guid attempt)
    {
        public readonly object Sync = new();
        public readonly long Generation = generation;
        public readonly Guid Attempt = attempt;
        public readonly HashSet<ulong> Users = [];
    }

    /// <summary>Computes the required half-room threshold, rounding odd listener counts upward.</summary>
    public static int RequiredVotes(int humanCount) => Math.Max(1, (humanCount + 1) / 2);

    /// <summary>Matches only an unambiguous Discord mention; legacy display names grant no ownership.</summary>
    public static bool IsRequester(string? requestedBy, ulong userId)
    {
        return requestedBy == $"<@{userId}>" || requestedBy == $"<@!{userId}>";
    }

    /// <summary>Decides direct skip access without granting any unrelated DJ privileges.</summary>
    public static bool CanSkipWithoutVoting(
        bool enabled,
        string? requestedBy,
        ulong userId,
        ulong? djRoleId,
        IEnumerable<ulong> memberRoleIds)
    {
        return !enabled || IsRequester(requestedBy, userId)
            || (djRoleId.HasValue && memberRoleIds.Contains(djRoleId.Value));
    }

    /// <summary>Records one eligible vote per user and discards votes from another attempt or departed listeners.</summary>
    public (int Count, int Required) RegisterVote(
        ulong guildId,
        long generation,
        Guid attempt,
        IEnumerable<ulong> listeners,
        ulong voter)
    {
        var humans = listeners.ToHashSet();
        var votes = _votes.AddOrUpdate(guildId,
            _ => new VoteState(generation, attempt),
            (_, old) => old.Generation == generation && old.Attempt == attempt
                ? old : new VoteState(generation, attempt));
        lock (votes.Sync)
        {
            votes.Users.IntersectWith(humans);

            if (humans.Contains(voter))
            {
                votes.Users.Add(voter);
            }

            return (votes.Users.Count, RequiredVotes(humans.Count));
        }
    }

    public void Forget(ulong guildId) => _votes.TryRemove(guildId, out _);

    public void Depart(ulong guildId, long generation, ulong userId)
    {
        if (_votes.TryGetValue(guildId, out var votes) && votes.Generation == generation)
        {
            lock (votes.Sync)
            {
                votes.Users.Remove(userId);
            }
        }
    }

    public (int Count, int Required, ulong? Voter) Snapshot(
        ulong guildId, long generation, Guid attempt, IEnumerable<ulong> listeners)
    {
        var humans = listeners.ToHashSet();
        var required = RequiredVotes(humans.Count);
        if (!_votes.TryGetValue(guildId, out var votes) || votes.Generation != generation || votes.Attempt != attempt)
        {
            return (0, required, null);
        }

        lock (votes.Sync)
        {
            votes.Users.IntersectWith(humans);
            return (votes.Users.Count, required, votes.Users.Count >= required ? votes.Users.First() : null);
        }
    }
}
