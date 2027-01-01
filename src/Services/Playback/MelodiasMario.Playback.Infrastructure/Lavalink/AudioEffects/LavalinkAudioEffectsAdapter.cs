using System.Collections.Concurrent;
using System.Collections.Immutable;
using Lavalink4NET.Players;
using Lavalink4NET.Rest;
using MelodiasMario.Playback.Core.AudioEffects;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.AudioEffects;

/// <summary>Stages SDK changes separately from dispatch and reads back the authoritative player.</summary>
public sealed class LavalinkAudioEffectsAdapter(
    LavalinkPlayerRegistry players,
    Func<ILavalinkPlayer, CancellationToken, Task<bool>> validate) : IAudioEffectsTransport
{
    private readonly ConcurrentDictionary<ILavalinkApiClient,
        (string SessionId, string Version, DateTimeOffset Expires, ImmutableHashSet<string> Filters)> _capabilities = new();

    /// <summary>Uses the shared session registry and the live Discord connection validator.</summary>
    public LavalinkAudioEffectsAdapter(GuildPlaybackSessions sessions, IValidationService validation)
        : this(sessions.Players, async (player, token) => (await validation.ValidateConnectionAsync(player, token)).IsValid)
    {
    }

    public Task<bool> ValidateAsync(PlayerHandle player, CancellationToken cancellationToken) =>
        validate(players.Resolve(player), cancellationToken);

    public void Stage(PlayerHandle player, PlaybackFilterState state) =>
        LavalinkFilterMapper.ApplyToSdk(players.Resolve(player).Filters, state);

    public async Task CommitAsync(PlayerHandle player, CancellationToken cancellationToken) =>
        await players.Resolve(player).Filters.CommitAsync(cancellationToken);

    public async Task<AudioEffectsObservation> ReadAsync(PlayerHandle handle, CancellationToken cancellationToken)
    {
        var player = players.Resolve(handle);
        var remote = await player.ApiClient.GetPlayerAsync(player.SessionId, handle.GuildId, cancellationToken);
        if (remote is null || remote.GuildId != handle.GuildId)
        {
            throw new InvalidOperationException("The remote filter snapshot belongs to another guild.");
        }

        TimeSpan? position = null;
        if (player.CurrentTrack is { } track && remote.CurrentTrack is { } current
            && current.Information.Identifier == track.Identifier && current.Information.SourceName == track.SourceName)
        {
            position = TimeSpan.FromTicks(Math.Clamp(current.Information.Position.Ticks, 0, track.Duration.Ticks));
        }

        return new(LavalinkFilterMapper.Snapshot(remote.Filters ?? new()), position, remote.IsPaused);
    }

    public async Task<IReadOnlySet<string>> GetSupportedFiltersAsync(PlayerHandle handle, CancellationToken token)
    {
        var player = players.Resolve(handle);
        if (_capabilities.TryGetValue(player.ApiClient, out var cached)
            && cached.SessionId == player.SessionId
            && cached.Expires > DateTimeOffset.UtcNow)
        {
            return cached.Filters;
        }

        var information = await player.ApiClient.RetrieveServerInformationAsync(token);
        var available = information.AvailableFilters.IsDefault
            ? ImmutableHashSet<string>.Empty
            : information.AvailableFilters.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
        _capabilities[player.ApiClient] = (player.SessionId, information.Version.ToString(), DateTimeOffset.UtcNow.AddMinutes(1), available);
        return available;
    }
}
