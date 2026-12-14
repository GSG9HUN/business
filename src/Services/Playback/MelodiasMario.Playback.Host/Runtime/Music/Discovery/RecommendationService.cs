using System.Collections.Concurrent;
using Lavalink4NET;
using Lavalink4NET.Rest.Entities.Tracks;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.MusicSettings;
using MelodiasMario.Playback.Core.MusicSettings.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Discovery;

/// <summary>Loads provider radio/mix recommendations and bounds automatic queue continuation.</summary>
/// <param name="audio">Resolves optional seed tracks.</param>
/// <param name="discoveryClient">Loads radio candidates without queue or player access.</param>
/// <param name="resolver">Resolves optional recommendation seed queries.</param>
/// <param name="serializer">Restores persisted source identities.</param>
/// <param name="setAutoplayUseCase">Validates the active voice session before changing autoplay.</param>
/// <param name="settings">Persists the independent opt-in autoplay setting.</param>
/// <param name="queue">Provides durable waiting state and conditional enqueue.</param>
/// <param name="sessions">Fences player generations and automatic queue decisions.</param>
/// <param name="localization">Formats responses through the existing catalogs.</param>
/// <param name="logger">Records provider failures and unavailable automatic continuation.</param>
public sealed class RecommendationService(
    IAudioService audio,
    IDiscoveryClient discoveryClient,
    ITrackSearchResolverService resolver,
    ITrackSerializer serializer,
    SetAutoplayUseCase setAutoplayUseCase,
    IMusicSettingsRepository settings,
    IQueueRepository queue,
    GuildPlaybackSessions sessions,
    ILocalizationService localization,
    ILogger<RecommendationService> logger) : IRecommendationService
{
    private const string AutomaticRequester = "autoplay";
    private readonly ConcurrentDictionary<ulong, GuildState> _states = new();

    /// <summary>Retains a bounded process-local recent history, manual revision and automatic chain count.</summary>
    private sealed class GuildState
    {
        public readonly object Sync = new();
        public readonly Queue<(string Source, string Name)> Recent = new();
        public long Revision;
        public int AutomaticCount;
    }

    /// <inheritdoc />
    public void ManualRequest(ulong guildId)
    {
        var state = _states.GetOrAdd(guildId, _ => new());
        lock (state.Sync)
        {
            state.Revision++;
            state.AutomaticCount = 0;
        }
    }

    /// <inheritdoc />
    public void ObserveEnded(ulong guildId, QueueItemRecord item)
    {
        if (!string.Equals(item.RequestedBy, AutomaticRequester, StringComparison.Ordinal))
        {
            // Shared playlist/mobile enqueue paths may bypass the Discord source-request adapter.
            ManualRequest(guildId);
        }

        try
        {
            var track = serializer.Deserialize(item.TrackIdentifier).ToLavalinkTrack();
            var state = _states.GetOrAdd(guildId, _ => new());
            lock (state.Sync)
            {
                state.Recent.Enqueue((Key(track), Name(track)));

                while (state.Recent.Count > 20)
                {
                    state.Recent.Dequeue();
                }
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Autoplay recent identity unavailable. Guild={GuildId}", guildId);
        }
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken token = default)
    {
        var guildId = message.Channel.Guild.Id;
        try
        {
            LavalinkTrack? seed = sessions.CaptureCurrent(guildId)?.Player.CurrentTrack;

            if (!string.IsNullOrWhiteSpace(arguments))
            {
                var loaded = await audio.Tracks.LoadTracksAsync(arguments, resolver.ResolveSearchMode(arguments), cancellationToken: token);
                seed = loaded.IsPlaylist ? null : loaded.Track;
            }

            if (seed is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var choices = await GetRecommendationsAsync(guildId, message.Author.Id, seed, token);

            if (choices.Count == 0)
            {
                return Fail(guildId, LocalizationKeys.RecommendationsUnavailable);
            }

            var text = string.Join("\n", choices.Select((track, index) =>
                $"{index + 1}. {Bound(track.Author)} - {Bound(track.Title)}\n{track.Uri}"));
            return PlaybackControlResult.Information(localization.Get(guildId, LocalizationKeys.RecommendationsList, text));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Recommendation lookup failed. Guild={GuildId}", guildId);
            return Fail(guildId, LocalizationKeys.RecommendationsUnavailable);
        }
    }

    /// <inheritdoc />
    public async Task<PlaybackControlResult> AutoplayAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken token = default)
    {
        var guildId = message.Channel.Guild.Id;
        var (enabled, changed, invalid) = await setAutoplayUseCase.ExecuteAsync(guildId, arguments,
            async ct => (await message.Channel.Guild.GetMemberAsync(message.Author.Id).WaitAsync(ct)).VoiceState?.Channel?.Id,
            ManualRequest, token);
        if (enabled is null)
        {
            return Fail(guildId, invalid ? LocalizationKeys.DiscoveryInvalid : LocalizationKeys.PlaybackWrongVoiceChannel);
        }

        var response = localization.Get(guildId, enabled.Value ? LocalizationKeys.AutoplayEnabled : LocalizationKeys.AutoplayDisabled);
        return changed ? PlaybackControlResult.Succeeded(response) with
        {
            ResponseTitleKey = enabled.Value ? LocalizationKeys.ResponseOutcomeAutoplayEnabledTitle
                : LocalizationKeys.ResponseOutcomeAutoplayDisabledTitle
        } : PlaybackControlResult.Information(response);
    }

    /// <inheritdoc />
    public async Task<bool> TryEnqueueAsync(PlaybackSession session, QueueItemRecord seed, CancellationToken token = default)
    {
        var state = _states.GetOrAdd(session.GuildId, _ => new());
        long revision;
        lock (state.Sync)
        {
            if (state.AutomaticCount >= 10)
            {
                return false;
            }

            revision = state.Revision;
        }

        if (!await settings.GetAutoplayAsync(session.GuildId, token))
        {
            return false;
        }

        try
        {
            var original = serializer.Deserialize(seed.TrackIdentifier).ToLavalinkTrack();
            // The track-ended path must return to the manual queue even when the provider stalls.
            using var lookup = CancellationTokenSource.CreateLinkedTokenSource(token);
            lookup.CancelAfter(TimeSpan.FromSeconds(3));
            var choices = await GetRecommendationsAsync(session.GuildId, null, original, lookup.Token);

            if (choices.Count == 0)
            {
                return false;
            }

            var track = choices[0];
            return await sessions.MutateAsync(session, async () =>
            {
                lock (state.Sync)
                {
                    if (state.Revision != revision || state.AutomaticCount >= 10)
                    {
                        return false;
                    }
                }

                if (!await settings.GetAutoplayAsync(session.GuildId, token))
                {
                    return false;
                }

                var item = new QueueItemToEnqueue(serializer.Serialize(new LavaLinkTrackWrapper(track)),
                    track.Uri?.ToString(), nameof(TrackSearchMode.None), AutomaticRequester);
                lock (state.Sync)
                {
                    if (state.Revision != revision || state.AutomaticCount >= 10)
                    {
                        return false;
                    }

                    // Reserve the slot before a commit can become uncertain.
                    state.AutomaticCount++;
                }

                var enqueued = await queue.EnqueueAutoplayIfEmptyAsync(session.GuildId, item, token);

                if (!enqueued)
                {
                    lock (state.Sync)
                    {
                        if (state.Revision == revision)
                        {
                            state.AutomaticCount--;
                        }
                    }
                }

                return enqueued;
            });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Autoplay unavailable; no remote playback retry. Guild={GuildId}", session.GuildId);
            return false;
        }
    }

    /// <summary>Loads real source recommendations and excludes the seed, recent history and queued occurrences.</summary>
    private async Task<IReadOnlyList<LavalinkTrack>> GetRecommendationsAsync(
        ulong guildId,
        ulong? userId,
        LavalinkTrack seed,
        CancellationToken token)
    {
        var radioSeed = seed;
        if (!string.Equals(seed.SourceName, "spotify", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(seed.SourceName, "youtube", StringComparison.OrdinalIgnoreCase))
        {
            var search = await audio.Tracks.LoadTracksAsync(seed.Author + " " + seed.Title,
                TrackSearchMode.YouTube, cancellationToken: token);
            if (search.Track is not { } youtube || !string.Equals(youtube.SourceName, "youtube", StringComparison.OrdinalIgnoreCase))
            {
                return [];
            }

            radioSeed = youtube;
        }

        var candidates = await discoveryClient.RecommendAsync(userId, radioSeed.SourceName ?? string.Empty, radioSeed.Identifier, token);
        if (candidates.Count == 0)
        {
            return [];
        }

        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Key(seed), Name(seed) };
        var state = _states.GetOrAdd(guildId, _ => new());
        lock (state.Sync)
        {
            foreach (var recent in state.Recent)
            {
                excluded.Add(recent.Source);
                excluded.Add(recent.Name);
            }
        }

        var waiting = await queue.GetQueuedItemsAsync(guildId, token);

        foreach (var item in waiting)
        {
            try
            {
                var track = serializer.Deserialize(item.TrackIdentifier).ToLavalinkTrack();
                excluded.Add(Key(track));
                excluded.Add(Name(track));
            }
            catch (Exception exception)
            {
                logger.LogDebug(exception, "Could not inspect queued recommendation identity. QueueItemId={QueueItemId}", item.Id);
            }
        }

        var result = new List<LavalinkTrack>();

        foreach (var encoded in candidates)
        {
            token.ThrowIfCancellationRequested();
            LavalinkTrack track;
            try
            {
                track = serializer.Deserialize(encoded).ToLavalinkTrack();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogDebug("Ignored an invalid radio candidate. Guild={GuildId}", guildId);
                continue;
            }

            if (track.IsLiveStream
                || excluded.Contains(Key(track))
                || excluded.Contains(Name(track)))
            {
                continue;
            }

            excluded.Add(Key(track));
            excluded.Add(Name(track));
            result.Add(track);

            if (result.Count == 5)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>Builds a source-specific stable identity.</summary>
    private static string Key(LavalinkTrack track) => track.SourceName + ":" + track.Identifier;

    /// <summary>Builds a display identity to suppress mirrored copies of the same recording.</summary>
    private static string Name(LavalinkTrack track) => "name:" + track.Author.Trim() + ":" + track.Title.Trim();

    /// <summary>Bounds provider metadata in a five-result response.</summary>
    private static string Bound(string value) => value.Length > 70 ? value[..67] + "..." : value;

    /// <summary>Creates a localized validation or availability result.</summary>
    private PlaybackControlResult Fail(ulong guildId, string key) =>
        PlaybackControlResult.Failed(localization.Get(guildId, key), key);
}
