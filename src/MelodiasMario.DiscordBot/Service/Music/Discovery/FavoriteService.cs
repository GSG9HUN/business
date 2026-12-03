using System.Globalization;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Constants;
using MelodiasMario.Infrastructure.Lavalink.Discovery;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Discovery;
using MelodiasMario.Interface.Service.Music.Events;
using MelodiasMario.Interface.Service.Music.Lifecycle;
using MelodiasMario.Interface.Service.Music.Playback;
using MelodiasMario.Interface.Service.Music.Playback.Models;
using MelodiasMario.Interface.Service.Music.Search;
using MelodiasMario.Interface.Service.Music.Tracks;
using MelodiasMario.Interface.Service.Presentation.Models;
using MelodiasMario.Service.Music.Lifecycle.Sessions;
using MelodiasMario.Wrapper.Lavalink;
using DiscoveryFavoriteService = MelodiasMario.Application.Discovery.Favorites.FavoriteService;

namespace MelodiasMario.Service.Music.Discovery;

/// <summary>Manages user-owned favorites while reusing the existing source and playback workflows.</summary>
/// <param name="favorites">Coordinates canonical owner-scoped favorite persistence.</param>
/// <param name="sources">Loads optional single-track source queries through the provider adapter.</param>
/// <param name="resolver">Resolves source search modes.</param>
/// <param name="serializer">Serializes stable source tracks.</param>
/// <param name="sessions">Validates player generations.</param>
/// <param name="connection">Joins or resolves a player for explicit favorite playback.</param>
/// <param name="events">Registers playback notifications.</param>
/// <param name="playback">Enqueues and starts through the canonical playback pipeline.</param>
/// <param name="recommendations">Resets automatic continuation on a manual request.</param>
/// <param name="localization">Formats guild-language responses.</param>
public sealed class FavoriteService(
    DiscoveryFavoriteService favorites,
    LavalinkDiscoverySourceProvider sources,
    ITrackSearchResolverService resolver,
    ITrackSerializer serializer,
    GuildPlaybackSessions sessions,
    IPlayerConnectionService connection,
    IPlaybackEventHandlerService events,
    ITrackPlaybackService playback,
    IRecommendationService recommendations,
    ILocalizationService localization
) : IFavoriteService
{
    private const string ListOperation = "list";
    private const string AddOperation = "add";
    private const string RemoveOperation = "remove";
    private const string PlayOperation = "play";
    private const int MaximumPage = 1000000;
    private const int MaximumTitleLength = 65;
    private const int TruncatedTitleLength = 62;
    private const string TruncationSuffix = "...";

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default
    )
    {
        var guildId = message.Channel.Guild.Id;
        var userId = message.Author.Id;
        var parts = arguments.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var operation = parts.Length == 0 ? ListOperation : parts[0].ToLowerInvariant();
        var argument = parts.Length == 2 ? parts[1].Trim() : string.Empty;

        if (operation == ListOperation)
        {
            var page = 1;

            if (argument.Length > 0
                && (!int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out page)
                    || page is < 1 or > MaximumPage))
            {
                return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
            }

            var request = new PaginationRequest(async (number, token) =>
            {
                var favoritePage = await favorites.GetPageAsync(userId, number, clampPage: true, token);
                var total = favoritePage.TotalItems;
                var pages = favoritePage.PageCount;
                var selected = favoritePage.Number;
                var items = favoritePage.Items;
                var lines = string.Join("\n", items.Select(item =>
                    $"**{item.Id}.** {MelodiasMario.Helper.DiscordTextSanitizer.EscapeMentions(Bound(item.Title))}"));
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
                Pagination = request with { InitialContent = initial }
            };
        }

        if (operation == AddOperation)
        {
            var track = sessions.CaptureCurrent(guildId)?.Player.CurrentTrack;

            if (argument.Length > 0)
            {
                track = await sources.LoadSingleAsync(argument, resolver.ResolveSearchMode(argument), cancellationToken);
            }

            if (track is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var source = LavalinkDiscoveryTrackCodec.Map(track) with
            {
                TrackIdentifier = serializer.Serialize(new LavaLinkTrackWrapper(track))
            };
            var item = await favorites.AddAsync(userId, source, cancellationToken);
            return PlaybackControlResult.Succeeded(localization.Get(
                guildId,
                LocalizationKeys.FavoriteAdded,
                item.Id,
                Bound(item.Title)
            )) with
            {
                ResponseTitleKey = LocalizationKeys.ResponseOutcomeFavoriteAddedTitle
            };
        }

        if (!long.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            || id <= 0)
        {
            return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
        }

        if (operation == RemoveOperation)
        {
            return await favorites.RemoveAsync(userId, id, cancellationToken)
                ? PlaybackControlResult.Succeeded(localization.Get(guildId, LocalizationKeys.FavoriteRemoved, id)) with
                {
                    ResponseTitleKey = LocalizationKeys.ResponseOutcomeFavoriteRemovedTitle
                }
                : Fail(guildId, LocalizationKeys.FavoriteMissing);
        }

        if (operation != PlayOperation)
        {
            return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
        }

        var favorite = await favorites.GetAsync(userId, id, cancellationToken);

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
        var result = await playback.PlayTheFoundMusicAsync(
            TrackLoadResult.CreateTrack(restored.ToLavalinkTrack()),
            session,
            message.Channel,
            $"<@{message.Author.Id}>",
            restored.ToLavalinkTrack().Uri?.ToString(),
            TrackSearchMode.None,
            cancellationToken
        );
        return result.Status switch
        {
            PlaybackStartStatus.Started or PlaybackStartStatus.Queued => PlaybackControlResult.Succeeded(
                localization.Get(guildId, LocalizationKeys.FavoritePlaying, id)
            ) with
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
    private static string Bound(string value) =>
        value.Length > MaximumTitleLength ? value[..TruncatedTitleLength] + TruncationSuffix : value;

    /// <summary>Creates a localized failure result.</summary>
    private PlaybackControlResult Fail(ulong guildId, string key) =>
        PlaybackControlResult.Failed(localization.Get(guildId, key), key);
}
