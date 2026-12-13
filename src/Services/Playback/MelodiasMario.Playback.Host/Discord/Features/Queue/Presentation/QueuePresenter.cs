using System.Globalization;
using DC_bot.Constants;
using DC_bot.Helper;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Music.Tracks;
using DC_bot.Interface.Service.Presentation.Models;
using MelodiasMario.Playback.Core.Queue.Models;

namespace DC_bot.Service.Presentation;

internal sealed class QueuePresenter(ILocalizationService localization)
{
    internal static void RegisterTitles()
    {
        ResponseTitles.Command(CommandNames.Remove, LocalizationKeys.ResponseQueueTitle, LocalizationKeys.ResponseRemoveSuccessTitle, LocalizationKeys.ResponseRemoveInfoTitle);
        ResponseTitles.Command(CommandNames.Move, LocalizationKeys.ResponseQueueTitle, LocalizationKeys.ResponseMoveSuccessTitle, LocalizationKeys.ResponseMoveInfoTitle);
        ResponseTitles.Command(CommandNames.SkipTo, LocalizationKeys.ResponseQueueTitle, LocalizationKeys.ResponseSkipToSuccessTitle, LocalizationKeys.ResponseSkipToInfoTitle);
        ResponseTitles.Command(CommandNames.QueueFind, LocalizationKeys.ResponseQueueSearchTitle);
        ResponseTitles.Outcome(LocalizationKeys.ShuffleCommandNotEnoughTracks, LocalizationKeys.ResponseHtmlShuffleCommandNotEnoughTracksTitle);
        ResponseTitles.Outcome(LocalizationKeys.HistoryCommandEmpty, LocalizationKeys.ResponseHtmlHistoryCommandEmptyTitle);
        ResponseTitles.Outcome(LocalizationKeys.QueueCommandInvalid, LocalizationKeys.ResponseOutcomeQueueCommandInvalidTitle);
        ResponseTitles.Outcome(LocalizationKeys.QueueCommandChanged, LocalizationKeys.ResponseQueueChangedTitle);
        ResponseTitles.Outcome(ValidationErrorKeys.QueueCapacityExceeded, LocalizationKeys.ResponseQueueFullTitle);
        ResponseTitles.Outcome(LocalizationKeys.QueueCommandEmpty, LocalizationKeys.ResponseQueueEmptyTitle);
        ResponseTitles.Outcome(LocalizationKeys.ClearCommandResponse, LocalizationKeys.ResponseQueueClearedTitle);
        ResponseTitles.Outcome(LocalizationKeys.ShuffleCommandResponse, LocalizationKeys.ResponseShuffleTitle);
    }

    public PaginationRequest BuildQueuePages(
        ulong guildId,
        IReadOnlyCollection<ILavaLinkTrack> tracks,
        ILavaLinkTrack? current)
    {
        var rows = tracks.Select((track, index) => localization.Get(guildId, LocalizationKeys.QueueDesignRow,
                index + 1, DiscordTextSanitizer.EscapeMentions(track.Title), FormatTrackDuration(track.Duration)))
            .ToArray();
        var request = DiscordPaginationService.FromItems(localization.Get(guildId, LocalizationKeys.QueueCommandEmbedTitle), rows);
        var heading = current is null ? string.Empty
            : localization.Get(guildId, LocalizationKeys.QueueDesignCurrent, DiscordTextSanitizer.EscapeMentions(current.Title));

        return new PaginationRequest(async (number, token) =>
        {
            var page = await request.LoadPageAsync(number, token);
            return page with
            {
                Description = heading + page.Description
            };
        });
    }

    /// <summary>Formats provider durations without wrapping hours or total minutes.</summary>
    private static string FormatTrackDuration(TimeSpan duration) =>
        duration.TotalHours >= 1 ? duration.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : duration.ToString(@"m\:ss", CultureInfo.InvariantCulture);

    public PaginationRequest BuildHistoryPages(ulong guildId, IReadOnlyCollection<PlaybackBatchRecord> batches) =>
        DiscordPaginationService.FromItems(localization.Get(guildId, LocalizationKeys.HistoryCommandTitle),
            HistoryRows(guildId, batches));

    internal string[] HistoryRows(ulong guildId, IReadOnlyCollection<PlaybackBatchRecord> batches)
    {
        return batches.Select(batch =>
        {
            var status = localization.Get(guildId, batch.CompletedAtUtc is null
                ? LocalizationKeys.HistoryCommandActive : LocalizationKeys.HistoryCommandCompleted);
            var entry = localization.Get(guildId, LocalizationKeys.HistoryCommandEntry,
                batch.TrackCount, batch.CreatedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture));
            return $"**#{batch.Id} · {status}**\n{entry}";
        }).ToArray();
    }
}
