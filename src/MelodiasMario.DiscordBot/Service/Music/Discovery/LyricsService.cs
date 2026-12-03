using System.Globalization;
using Lavalink4NET.Tracks;
using MelodiasMario.Constants;
using MelodiasMario.Infrastructure.Lavalink.Discovery;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Discovery;
using MelodiasMario.Interface.Service.Music.Playback.Models;
using MelodiasMario.Interface.Service.Music.Search;
using MelodiasMario.Service.Music.Lifecycle.Sessions;
using MelodiasMario.Service.Presentation;
using Microsoft.Extensions.Logging;
using DiscoveryLyricsService = MelodiasMario.Application.Discovery.Lyrics.LyricsService;

namespace MelodiasMario.Service.Music.Discovery;

/// <summary>Retrieves paginated lyrics from the configured LavaLyrics plugin, without changing playback.</summary>
/// <param name="lyrics">Coordinates provider lyrics text and line fallback.</param>
/// <param name="sources">Loads optional search seeds through the existing provider adapter.</param>
/// <param name="resolver">Resolves the existing source search rules.</param>
/// <param name="sessions">Supplies the owned current track.</param>
/// <param name="localization">Formats command results in the guild language.</param>
/// <param name="logger">Records provider failures without including credentials or lyrics.</param>
public sealed class LyricsService(
    DiscoveryLyricsService lyrics,
    LavalinkDiscoverySourceProvider sources,
    ITrackSearchResolverService resolver,
    GuildPlaybackSessions sessions,
    ILocalizationService localization,
    ILogger<LyricsService> logger
) : ILyricsService
{
    private const string PageArgumentPrefix = "--page ";
    private const int MaximumPage = 100;

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default
    )
    {
        var guildId = message.Channel.Guild.Id;
        var query = arguments.Trim();
        var page = 1;
        var pageMarker = query.LastIndexOf(PageArgumentPrefix, StringComparison.Ordinal);

        if (pageMarker >= 0)
        {
            if (!int.TryParse(query[(pageMarker + PageArgumentPrefix.Length)..], NumberStyles.None, CultureInfo.InvariantCulture, out page)
                || page is < 1 or > MaximumPage)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
            }

            query = query[..pageMarker].Trim();
        }

        try
        {
            LavalinkTrack? track;

            if (query.Length == 0)
            {
                track = sessions.CaptureCurrent(guildId)?.Player.CurrentTrack;
            }
            else
            {
                track = await sources.LoadSingleAsync(query, resolver.ResolveSearchMode(query), cancellationToken);
            }

            if (track is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var playable = await LavalinkDiscoveryTrackCodec.GetPlayableIdentifierAsync(track, cancellationToken);
            var text = await lyrics.GetAsync(playable, cancellationToken);

            if (string.IsNullOrWhiteSpace(text))
            {
                return Fail(guildId, LocalizationKeys.LyricsUnavailable);
            }

            var snapshot = DiscordPaginationService.FromText(
                localization.Get(guildId, LocalizationKeys.ResponseLyricsTitle),
                text,
                page
            );
            var request = new MelodiasMario.Interface.Service.Presentation.Models.PaginationRequest(async (number, token) =>
            {
                var content = await snapshot.LoadPageAsync(number, token);
                return content with
                {
                    Description = localization.Get(guildId, LocalizationKeys.LyricsDesignBody,
                        MelodiasMario.Helper.DiscordTextSanitizer.EscapeMentions(track.Title),
                        MelodiasMario.Helper.DiscordTextSanitizer.EscapeMentions(track.Author),
                        content.Number, content.PageCount, content.Description)
                };
            }, page);
            var initial = await request.LoadPageAsync(page, cancellationToken);

            if (page > initial.PageCount)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryInvalid);
            }

            return PlaybackControlResult.Succeeded(localization.Get(guildId, LocalizationKeys.LyricsPage,
                track.Title, initial.Number, initial.PageCount, initial.Description)) with
            {
                Pagination = request with { InitialContent = initial }
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Lyrics lookup failed. Guild={GuildId}", guildId);
            return Fail(guildId, LocalizationKeys.LyricsUnavailable);
        }
    }

    /// <summary>Creates a localized unavailable or validation result.</summary>
    private PlaybackControlResult Fail(ulong guildId, string key) =>
        PlaybackControlResult.Failed(localization.Get(guildId, key), key);
}
