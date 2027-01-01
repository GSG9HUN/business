using System.Threading.Channels;
using DSharpPlus.Entities;
using MelodiasMario.Playback.Infrastructure.Clients;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.Membership;

/// <summary>Coalesces Discord lifecycle events and retries the latest intent per guild.</summary>
internal sealed class GuildMembershipWorker(IdentityMembershipClient identity, ILogger<GuildMembershipWorker> logger)
{
    private const int MaximumRetryExponent = 6;
    private const int SnowflakeTimestampShift = 22;
    private const int WakeSignalCapacity = 1;

    private readonly object _gate = new();
    private readonly Dictionary<ulong, Change> _pending = [];
    private readonly Dictionary<int, Inventory> _inventories = [];
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(WakeSignalCapacity);

    public void Ready(int shard, int count, IReadOnlyList<ulong> ids)
    {
        if (count < 1 || shard < 0 || shard >= count || ids.Any(id => id == 0 || !BelongsToShard(id, shard, count)))
        {
            logger.LogWarning("Skipping an inconsistent Discord READY inventory for shard {Shard}", shard);
            return;
        }

        lock (_gate)
        {
            _inventories[shard] = new Inventory(shard, count, ids.ToHashSet());
            _wake.Writer.TryWrite(true);
        }
    }

    public void Joined(DiscordGuild guild, ulong botId)
    {
        if (!guild.IsUnavailable)
        {
            Enqueue(guild.Id, guild, botId);
        }
    }

    public void Deleted(ulong guildId, bool unavailable)
    {
        if (!unavailable)
        {
            Enqueue(guildId, null, 0);
        }
    }

    private void Enqueue(ulong id, DiscordGuild? guild, ulong botId)
    {
        lock (_gate)
        {
            // READY may be awaiting Identity while Discord delivers a newer join or removal.
            foreach (var inventory in _inventories.Values)
            {
                inventory.Observed.Add(id);
            }

            _pending[id] = new Change(id, guild, botId);
            _wake.Writer.TryWrite(true);
        }
    }

    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            Work? item;
            TimeSpan delay;
            lock (_gate)
            {
                item = _inventories.Values.Cast<Work>().Concat(_pending.Values)
                    .MinBy(work => work.Due);
                delay = item is null ? Timeout.InfiniteTimeSpan : item.Due - DateTimeOffset.UtcNow;
            }

            if (item is null || delay > TimeSpan.Zero)
            {
                using var wake = CancellationTokenSource.CreateLinkedTokenSource(ct);
                wake.CancelAfter(delay);
                try
                {
                    await _wake.Reader.ReadAsync(wake.Token);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    // A retry is due.
                }

                continue;
            }

            try
            {
                if (item is Inventory inventory)
                {
                    await ReconcileAsync(inventory, ct);
                }
                else if (item is Change change)
                {
                    await ApplyAsync(change, ct);
                }
            }
            catch (Exception error) when (!ct.IsCancellationRequested)
            {
                item.Due = DateTimeOffset.UtcNow.AddSeconds(1 << Math.Min(++item.Failures, MaximumRetryExponent));
                logger.LogWarning(error, "Membership sync failed for guild {GuildId} or shard {Shard}, retrying at {Due}",
                    (item as Change)?.Id, (item as Inventory)?.Shard, item.Due);
            }
        }
    }

    private async Task ReconcileAsync(Inventory inventory, CancellationToken ct)
    {
        var active = await identity.ActiveGuildsAsync(ct);
        lock (_gate)
        {
            if (_inventories.GetValueOrDefault(inventory.Shard) != inventory)
            {
                return;
            }

            _inventories.Remove(inventory.Shard);
            foreach (var id in active.Concat(_pending.Keys).Distinct().ToArray())
            {
                if (BelongsToShard(id, inventory.Shard, inventory.Count)
                    && !inventory.Ids.Contains(id) && !inventory.Observed.Contains(id))
                {
                    Enqueue(id, null, 0);
                }
            }
        }
    }

    private async Task ApplyAsync(Change change, CancellationToken ct)
    {
        var version = await identity.BeginAsync(change.Id, ct);
        var snapshot = change.Guild is null
            ? null
            : await DiscordRoster.ReadAsync(change.Guild, change.BotId, ct);
        lock (_gate)
        {
            if (_pending.GetValueOrDefault(change.Id) != change)
            {
                return;
            }
        }

        await identity.CommitAsync(change.Id, version, snapshot, ct);
        lock (_gate)
        {
            if (_pending.GetValueOrDefault(change.Id) == change)
            {
                _pending.Remove(change.Id);
            }
        }
    }

    internal static bool BelongsToShard(ulong id, int shard, int count) =>
        (id >> SnowflakeTimestampShift) % (ulong)count == (ulong)shard;

    private abstract class Work
    {
        public DateTimeOffset Due { get; set; } = DateTimeOffset.UtcNow;
        public int Failures
        {
            get; set;
        }
    }

    private sealed class Change(ulong id, DiscordGuild? guild, ulong botId) : Work
    {
        public ulong Id { get; } = id;
        public DiscordGuild? Guild { get; } = guild;
        public ulong BotId { get; } = botId;
    }

    private sealed class Inventory(int shard, int count, HashSet<ulong> ids) : Work
    {
        public HashSet<ulong> Observed { get; } = [];
        public int Shard { get; } = shard;
        public int Count { get; } = count;
        public HashSet<ulong> Ids { get; } = ids;
    }
}
