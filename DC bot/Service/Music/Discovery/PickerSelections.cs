using System.Collections.Concurrent;

namespace DC_bot.Service.Music.Discovery;

/// <summary>One live choice per Discord user and guild. Disposing an old request cannot remove its replacement.</summary>
internal sealed class PickerSelections
{
    private readonly ConcurrentDictionary<(ulong Guild, ulong User), Selection> _active = new();

    internal Selection Begin(ulong guildId, ulong userId)
    {
        var key = (guildId, userId);
        var next = new Selection(this, key);

        while (!_active.TryAdd(key, next))
        {
            if (_active.TryGetValue(key, out var previous) && _active.TryUpdate(key, next, previous))
            {
                previous.Dispose();
                break;
            }
        }

        return next;
    }

    internal void Cancel(ulong guildId, ulong userId)
    {
        if (_active.TryRemove((guildId, userId), out var selection))
        {
            selection.Dispose();
        }
    }

    internal sealed class Selection(PickerSelections selections, (ulong Guild, ulong User) key) : IDisposable
    {
        private readonly TaskCompletionSource<int?> _choice = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal bool IsCurrent => selections._active.GetValueOrDefault(key) == this;

        internal bool Choose(int index) => IsCurrent && _choice.TrySetResult(index);

        internal Task<int?> WaitAsync(TimeSpan timeout, CancellationToken token) => _choice.Task.WaitAsync(timeout, token);

        public void Dispose()
        {
            selections._active.TryRemove(new KeyValuePair<(ulong, ulong), Selection>(key, this));
            _choice.TrySetResult(null);
        }
    }
}
