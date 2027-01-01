using System.Globalization;
using Lavalink4NET;
using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Runtime.Music.Discovery;

/// <summary>Retrieves paginated lyrics from the configured LavaLyrics plugin, without changing playback.</summary>
/// <param name="discoveryClient">Requests lyrics for the captured playable source.</param>
/// <param name="audio">Loads optional search seeds through existing source providers.</param>
/// <param name="resolver">Resolves the existing source search rules.</param>
/// <param name="sessions">Supplies the owned current track.</param>
/// <param name="localization">Formats command results in the guild language.</param>
/// <param name="logger">Records provider failures without including credentials or lyrics.</param>
public sealed class LyricsService(
    IDiscoveryClient discoveryClient,
    IAudioService audio,
    ITrackSearchResolverService resolver,
    GuildPlaybackSessions sessions,
    ILocalizationService localization,
    ILogger<LyricsService> logger) : ILyricsService
{

    /// <inheritdoc />
    public async Task<PlaybackControlResult> ExecuteAsync(
        IDiscordMessage message,
        string arguments,
        CancellationToken cancellationToken = default)
    {
        var guildId = message.Channel.Guild.Id;
        var query = arguments.Trim();
        var page = 1;
        var pageMarker = query.LastIndexOf("--page ", StringComparison.Ordinal);

        if (pageMarker >= 0)
        {
            if (!int.TryParse(query[(pageMarker + 7)..], NumberStyles.None, CultureInfo.InvariantCulture, out page)
                || page is < 1 or > 100)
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
                var loaded = await audio.Tracks.LoadTracksAsync(query, resolver.ResolveSearchMode(query), cancellationToken: cancellationToken);
                track = loaded.IsPlaylist ? null : loaded.Track;
            }

            if (track is null)
            {
                return Fail(guildId, LocalizationKeys.DiscoveryNoTrack);
            }

            var playable = await track.GetPlayableTrackAsync(cancellationToken: cancellationToken);
            var text = await discoveryClient.GetLyricsAsync(message.Author.Id, playable.ToString(), cancellationToken);

            if (string.IsNullOrWhiteSpace(text))
            {
                return Fail(guildId, LocalizationKeys.LyricsUnavailable);
            }

            var snapshot = DiscordPaginationService.FromText(localization.Get(guildId, LocalizationKeys.ResponseLyricsTitle), text, page);
            var request = new MelodiasMario.Playback.Host.Discord.Common.Presentation.Models.PaginationRequest(async (number, token) =>
            {
                var content = await snapshot.LoadPageAsync(number, token);
                return content with
                {
                    Description = localization.Get(guildId, LocalizationKeys.LyricsDesignBody,
                        MelodiasMario.Playback.Host.Discord.Common.Presentation.DiscordTextSanitizer.EscapeMentions(track.Title),
                        MelodiasMario.Playback.Host.Discord.Common.Presentation.DiscordTextSanitizer.EscapeMentions(track.Author),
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
                Pagination = request with
                {
                    InitialContent = initial
                }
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
