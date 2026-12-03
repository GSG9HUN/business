using MelodiasMario.Constants;
using MelodiasMario.Helper;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Tracks;
using MelodiasMario.Interface.Service.Presentation.Models;
using MelodiasMario.Service.Presentation;
using System.Globalization;

namespace MelodiasMario.Presentation.Pagination;

/// <summary>Formats queue snapshots without owning or replacing pagination sessions.</summary>
/// <param name="localization">Resolves queue titles, rows and current-track headings.</param>
public sealed class QueuePageBuilder(ILocalizationService localization)
{
    private const string HourDurationFormat = @"h\:mm\:ss";
    private const string MinuteDurationFormat = @"m\:ss";

    /// <summary>Builds queue pages with the established current-track heading and duration formatting.</summary>
    public PaginationRequest BuildQueuePages(ulong guildId, IReadOnlyCollection<ILavaLinkTrack> tracks, ILavaLinkTrack? current)
    {
        var rows = tracks.Select((track, index) => localization.Get(
            guildId,
            LocalizationKeys.QueueDesignRow,
            index + 1,
            DiscordTextSanitizer.EscapeMentions(track.Title),
            FormatTrackDuration(track.Duration)
        ))
            .ToArray();
        var request = DiscordPaginationService.FromItems(localization.Get(guildId, LocalizationKeys.QueueCommandEmbedTitle), rows);
        var heading = current is null ? string.Empty
            : localization.Get(guildId, LocalizationKeys.QueueDesignCurrent, DiscordTextSanitizer.EscapeMentions(current.Title));

        return new PaginationRequest(async (number, token) =>
        {
            var page = await request.LoadPageAsync(number, token);
            return page with { Description = heading + page.Description };
        });
    }

    /// <summary>Formats provider durations without wrapping hours or total minutes.</summary>
    private static string FormatTrackDuration(TimeSpan duration) =>
        duration.TotalHours >= 1 ? duration.ToString(HourDurationFormat, CultureInfo.InvariantCulture)
            : duration.ToString(MinuteDurationFormat, CultureInfo.InvariantCulture);
}
