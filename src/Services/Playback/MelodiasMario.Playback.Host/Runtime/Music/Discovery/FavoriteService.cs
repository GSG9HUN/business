using System.Globalization;
using Lavalink4NET;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation.Models;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;

namespace MelodiasMario.Playback.Host.Runtime.Music.Discovery;

/// <summary>Manages user-owned favorites while reusing the existing source and playback workflows.</summary>
/// <param name="discoveryClient">Persists owner-scoped favorites.</param>
/// <param name="audio">Loads optional single-track source queries.</param>
/// <param name="resolver">Resolves source search modes.</param>
/// <param name="serializer">Serializes stable source tracks.</param>
/// <param name="sessions">Validates player generations.</param>
/// <param name="connection">Joins or resolves a player for explicit favorite playback.</param>
/// <param name="events">Registers playback notifications.</param>
/// <param name="playback">Enqueues and starts through the canonical playback pipeline.</param>
/// <param name="recommendations">Resets automatic continuation on a manual request.</param>
/// <param name="localization">Formats guild-language responses.</param>
public sealed class FavoriteService(
    IDiscoveryClient discoveryClient,
    IAudioService audio,
    ITrackSearchResolverService resolver,
    ITrackSerializer serializer,
    GuildPlaybackSessions sessions,
    IPlayerConnectionService connection,
    IPlaybackEventHandlerService events,
    ITrackPlaybackService playback,
    IRecommendationService recommendations,
    ILocalizationService localization) : IFavoriteService
{

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await RunCommandAsync(message, arguments, cancellationToken);
        }
        catch (DiscoveryUnavailableException)
        {
            return Fail(message.Channel.Guild.Id, ValidationErrorKeys.LavalinkError);
        }
    }

    private async Task<PlaybackControlResult> RunCommandAsync(IDiscordMessage message, string arguments, CancellationToken cancellationToken)
    {
        var guildId = message.Channel.Guild.Id;
        var userId = message.Author.Id;
        var parts = arguments.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var operation = parts.Length == 0 ? "list" : parts[0].ToLowerInvariant();
        var argument = parts.Length == 2 ? parts[1].Trim() : string.Empty;

        if (operation == "list")
        {
            var page = 1;

            if (argument.Length > 0
                && (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out page)
                    || page is < 1 or > 1000000))
            {
                return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
            }

            var request = new PaginationRequest(async (number, token) =>
            {
                var result = await discoveryClient.ListAsync(userId, number, true, token);
                var total = result.Total;
                var pages = Math.Max(1, (int)Math.Ceiling(total / 10d));
                var selected = result.Page;
                var items = result.Items;
                var lines = string.Join("\n", items.Select(item =>
                    $"**{item.Id}.** {MelodiasMario.Playback.Host.Discord.Common.Presentation.DiscordTextSanitizer.EscapeMentions(Bound(item.Title))}"));
                return new PaginationPage(localization.Get(guildId, LocalizationKeys.PaginationFavoritesTitle),
                    lines, selected, pages, total);
            }, page);
            var initial = await request.LoadPageAsync(page, cancellationToken);

            if (initial.TotalItems == 0)
            {
                return Fail(guildId, LocalizationKeys.FavoriteEmpty);
            }

            return PlaybackControlResult.Succeeded(localization.Get(guildId,
                initial.TotalItems == 0 ? LocalizationKeys.FavoriteEmpty : LocalizationKeys.FavoriteList,
                initial.Number, initial.Description)) with
            {
                Pagination = request with
                {
                    InitialContent = initial
                }
            };
        }

        if (operation == "add")
        {
            var track = sessions.CaptureCurrent(guildId)?.Player.CurrentTrack;

            if (argument.Length > 0)
            {
                var loaded = await audio.Tracks.LoadTracksAsync(argument, resolver.ResolveSearchMode(argument), cancellationToken: cancellationToken);
                track = loaded.IsPlaylist ? null : loaded.Track;
            }

            if (track is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var seed = new TrackSeed(track.SourceName ?? string.Empty, track.Identifier, serializer.Serialize(new LavaLinkTrackWrapper(track)),
                track.Title, track.Author, track.Uri?.ToString());
            var item = await discoveryClient.SaveAsync(userId, seed, cancellationToken);
            return PlaybackControlResult.Succeeded(localization.Get(guildId, LocalizationKeys.FavoriteAdded, item.Id, Bound(item.Title))) with
            {
                ResponseTitleKey = LocalizationKeys.ResponseOutcomeFavoriteAddedTitle
            };
        }

        if (!long.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            || id <= 0)
        {
            return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
        }

        if (operation == "remove")
        {
            return await discoveryClient.RemoveAsync(userId, id, cancellationToken)
                ? PlaybackControlResult.Succeeded(localization.Get(guildId, LocalizationKeys.FavoriteRemoved, id)) with
                {
                    ResponseTitleKey = LocalizationKeys.ResponseOutcomeFavoriteRemovedTitle
                }
                : Fail(guildId, LocalizationKeys.FavoriteMissing);
        }

        if (operation != "play")
        {
            return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
        }

        var favorite = await discoveryClient.GetAsync(userId, id, cancellationToken);

        if (favorite is null)
        {
            return Fail(guildId, LocalizationKeys.FavoriteMissing);
        }

        var guild = message.Channel.Guild;
        var member = await guild.GetMemberAsync(userId)
            .WaitAsync(cancellationToken);
        var voice = member.VoiceState?.Channel;
        var current = sessions.CaptureCurrent(guildId);

        if (voice is null
            || (current is not null && current.Player.VoiceChannelId != voice.Id))
        {
            return Fail(guildId, LocalizationKeys.PlaybackWrongVoiceChannel);
        }

        var voiceWrapper = voice;
        var (player, _, _, valid) = await connection.TryJoinAndValidateAsync(message, voiceWrapper, cancellationToken);
        var session = valid && player is not null ? sessions.Capture(guildId, player) : null;

        if (session is null || player!.VoiceChannelId != voice.Id)
        {
            return Fail(guildId, ValidationErrorKeys.BotIsNotConnectedError);
        }

        events.RegisterPlaybackFinishedHandler(guildId, player, message.Channel);
        recommendations.ManualRequest(guildId);
        var restored = serializer.Deserialize(favorite.TrackIdentifier);
        var result = await playback.PlayTheFoundMusicAsync(TrackLoadResult.CreateTrack(restored.ToLavalinkTrack()),
            session, message.Channel, $"<@{message.Author.Id}>", restored.ToLavalinkTrack().Uri?.ToString(),
            TrackSearchMode.None, cancellationToken);
        return result.Status switch
        {
            PlaybackStartStatus.Started or PlaybackStartStatus.Queued => PlaybackControlResult.Succeeded(
                localization.Get(guildId, LocalizationKeys.FavoritePlaying, id)) with
            {
                ResponseTitleKey = LocalizationKeys.ResponseOutcomeFavoritePlayingTitle
            },
            PlaybackStartStatus.QueueFull => Fail(guildId, ValidationErrorKeys.QueueCapacityExceeded),
            PlaybackStartStatus.StartedStatePending => Fail(guildId, ValidationErrorKeys.PlaybackStatePending),
            PlaybackStartStatus.Unknown => Fail(guildId, ValidationErrorKeys.PlaybackOutcomeUnknown),
            PlaybackStartStatus.Superseded => Fail(guildId, ValidationErrorKeys.PlaybackSuperseded),
            PlaybackStartStatus.Busy => Fail(guildId, ValidationErrorKeys.PlaybackBusy),
            _ => Fail(guildId, ValidationErrorKeys.LavalinkError)
        };
    }

    /// <summary>Bounds user-facing provider metadata for Discord message limits.</summary>
    private static string Bound(string value) => value.Length > 65 ? value[..62] + "..." : value;

    /// <summary>Creates a localized failure result.</summary>
    private PlaybackControlResult Fail(ulong guildId, string key) =>
        PlaybackControlResult.Failed(localization.Get(guildId, key), key);
}
