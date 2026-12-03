using System.Collections.Concurrent;
using Lavalink4NET.Rest.Entities.Tracks;
using Lavalink4NET.Tracks;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;
using MelodiasMario.Constants;
using MelodiasMario.Infrastructure.Lavalink.Discovery;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Discovery;
using MelodiasMario.Interface.Service.Music.Playback.Models;
using MelodiasMario.Interface.Service.Music.Search;
using MelodiasMario.Interface.Service.Music.Tracks;
using MelodiasMario.Interface.Service.Persistence.Models.Queue;
using MelodiasMario.Interface.Service.Persistence.Queue;
using MelodiasMario.Service.Music.Lifecycle.Models;
using MelodiasMario.Service.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;
using DiscoveryRecommendationService = MelodiasMario.Application.Discovery.Recommendations.RecommendationService;

namespace MelodiasMario.Service.Music.Discovery;

/// <summary>Loads provider radio/mix recommendations and bounds automatic queue continuation.</summary>
/// <param name="sources">Loads explicit recommendation seeds through the existing source provider.</param>
/// <param name="resolver">Resolves optional recommendation seed queries.</param>
/// <param name="serializer">Restores persisted source identities.</param>
/// <param name="settings">Persists the independent opt-in autoplay setting.</param>
/// <param name="queue">Provides durable waiting state and conditional enqueue.</param>
/// <param name="sessions">Fences player generations and automatic queue decisions.</param>
/// <param name="localization">Formats responses through the existing catalogs.</param>
/// <param name="logger">Records provider failures and unavailable automatic continuation.</param>
/// <param name="recommendations">Coordinates canonical candidate filtering and existing queue exclusions.</param>
public sealed class RecommendationService(
    LavalinkDiscoverySourceProvider sources,
    ITrackSearchResolverService resolver,
    ITrackSerializer serializer,
    IDiscoverySettingsRepository settings,
    IQueueRepository queue,
    GuildPlaybackSessions sessions,
    ILocalizationService localization,
    ILogger<RecommendationService> logger,
    DiscoveryRecommendationService recommendations
) : IRecommendationService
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
                seed = await sources.LoadSingleAsync(arguments, resolver.ResolveSearchMode(arguments), token);
            }

            if (seed is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var choices = await GetRecommendationsAsync(guildId, seed, token);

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
        var value = arguments.Trim().ToLowerInvariant();

        if (value is "" or "status")
        {
            var enabled = await settings.GetAutoplayAsync(guildId, token);
            return PlaybackControlResult.Information(localization.Get(guildId,
                enabled ? LocalizationKeys.AutoplayEnabled : LocalizationKeys.AutoplayDisabled));
        }

        if (value is not ("on" or "off"))
        {
            return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
        }

        var member = await message.Channel.Guild.GetMemberAsync(message.Author.Id)
            .WaitAsync(token);
        var session = sessions.CaptureCurrent(guildId);

        if (session is null
            || member.VoiceState?.Channel?.Id != session.Player.VoiceChannelId)
        {
            return Fail(guildId, LocalizationKeys.PlaybackWrongVoiceChannel);
        }

        var reservation = sessions.ReserveControl(session, "AutoplaySetting");
        try
        {
            sessions.ValidateControl(session, reservation);
            await settings.SetAutoplayAsync(guildId, value == "on", token);
            ManualRequest(guildId);
            return PlaybackControlResult.Succeeded(localization.Get(guildId,
                value == "on" ? LocalizationKeys.AutoplayEnabled : LocalizationKeys.AutoplayDisabled)) with
        {
            ResponseTitleKey = value == "on" ? LocalizationKeys.ResponseOutcomeAutoplayEnabledTitle
                : LocalizationKeys.ResponseOutcomeAutoplayDisabledTitle
        };
        }
        finally
        {
            sessions.ReleaseControl(reservation);
        }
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
            var choices = await GetRecommendationsAsync(session.GuildId, original, token);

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

                var item = new QueueItemToEnqueue(track.TrackIdentifier,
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

    /// <summary>Delegates candidate policy while exposing the existing recent-state snapshot at its original read point.</summary>
    private Task<IReadOnlyList<DiscoveryTrack>> GetRecommendationsAsync(
        ulong guildId,
        LavalinkTrack seed,
        CancellationToken cancellationToken
    )
    {
        return recommendations.GetAsync(
            guildId,
            LavalinkDiscoveryTrackCodec.Map(seed),
            () =>
            {
                var state = _states.GetOrAdd(guildId, _ => new());

                lock (state.Sync)
                {
                    return state.Recent.Select(recent => new RecommendationIdentity(recent.Source, recent.Name))
                        .ToArray();
                }
            },
            cancellationToken
        );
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
