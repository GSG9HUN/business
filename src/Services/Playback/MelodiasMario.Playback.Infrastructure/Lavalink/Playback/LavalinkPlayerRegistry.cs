using System.Collections.Concurrent;
using Lavalink4NET.Players;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

/// <summary>Holds the SDK references for one playback runtime. Session ownership stays in Core.</summary>
public sealed class LavalinkPlayerRegistry : IPlaybackTransport
{
    private sealed record Binding(PlayerHandle Handle, ILavalinkPlayer Player);

    private readonly ConcurrentDictionary<ulong, Binding> _bindings = new();

    public PlayerHandle Bind(ulong guildId, ILavalinkPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var handle = new PlayerHandle(guildId);
        if (!_bindings.TryAdd(guildId, new Binding(handle, player)))
        {
            throw new PlaybackOperationBusyException("A player is already bound to this guild.");
        }

        return handle;
    }

    public PlayerHandle? Find(ulong guildId, ILavalinkPlayer player) =>
        _bindings.TryGetValue(guildId, out var binding) && ReferenceEquals(binding.Player, player)
            ? binding.Handle
            : null;

    public ILavalinkPlayer? TryResolve(PlayerHandle handle) =>
        _bindings.TryGetValue(handle.GuildId, out var binding) && ReferenceEquals(binding.Handle, handle)
            ? binding.Player
            : null;

    public ILavalinkPlayer Resolve(PlayerHandle handle) =>
        TryResolve(handle) ?? throw new PlaybackSessionExpiredException();

    public string? GetCurrentTrack(PlayerHandle handle) => TryResolve(handle)?.CurrentTrack?.ToString();

    public void Release(PlayerHandle handle)
    {
        if (_bindings.TryGetValue(handle.GuildId, out var binding) && ReferenceEquals(binding.Handle, handle))
        {
            _bindings.TryRemove(new KeyValuePair<ulong, Binding>(handle.GuildId, binding));
        }
    }

    /// <summary>
    /// Compares encoded tracks directly or by parsed source and identifier when serialized bytes differ.
    /// </summary>
    /// <param name="expectedEncoded">The expected encoded supplied for this operation.</param>
    /// <param name="receivedEncoded">The received encoded supplied for this operation.</param>
    /// <returns>Whether the requested check or operation succeeded.</returns>
    public bool MatchesTrackIdentity(string? expectedEncoded, string receivedEncoded)
    {
        if (string.IsNullOrWhiteSpace(expectedEncoded)
            || string.IsNullOrWhiteSpace(receivedEncoded))
        {
            return false;
        }

        if (
            string.Equals(
            expectedEncoded,
            receivedEncoded,
            StringComparison.Ordinal))
        {
            return true;
        }

        if (!LavalinkTrack.TryParse(expectedEncoded, null, out var expected)
            || !LavalinkTrack.TryParse(receivedEncoded, null, out var received))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(expected.SourceName)
            || string.IsNullOrWhiteSpace(expected.Identifier)
            || string.IsNullOrWhiteSpace(received.SourceName)
            || string.IsNullOrWhiteSpace(received.Identifier))
        {
            return false;
        }

        return string.Equals(expected.SourceName, received.SourceName, StringComparison.Ordinal)
            && string.Equals(expected.Identifier, received.Identifier, StringComparison.Ordinal);
    }


}
