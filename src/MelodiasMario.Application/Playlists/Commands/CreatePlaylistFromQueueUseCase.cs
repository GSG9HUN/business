using MelodiasMario.Application.Playlists.Configuration;
using MelodiasMario.Application.Playlists.Models;
using MelodiasMario.Application.Playlists.Ports;
using MelodiasMario.Application.Queue.Ports;
using MelodiasMario.Domain.Playlists;
using MelodiasMario.Interface.Service.Persistence.Exceptions;
using MelodiasMario.Interface.Service.Persistence.Models.Playlists;
using MelodiasMario.Interface.Service.Persistence.Playlists;

namespace MelodiasMario.Application.Playlists.Commands;


/// <summary>Validates immutable queue occurrences before atomically saving a named playlist snapshot.</summary>
/// <param name="queueReader">Reads captured occurrences without playback mutation capabilities.</param>
/// <param name="playlistRepository">Owns the unchanged atomic snapshot transaction.</param>
/// <param name="decoder">Decodes persisted source identities without a live player.</param>
/// <param name="options">The configured playlist limits.</param>
public sealed class CreatePlaylistFromQueueUseCase(
    IQueueReader queueReader,
    IPlaylistRepository playlistRepository,
    IPlaylistSnapshotTrackDecoder decoder,
    PlaylistOptions options
)
{
    private const int MaximumSnapshotValueLength = 1024;
    private const string QueueTrackSource = "Queue";


    /// <summary>Validates ownership, source URLs and ordered occurrences, then commits the complete snapshot once.</summary>
    public async Task<QueuePlaylistCreationResult> ExecuteAsync(
        ulong guildId,
        string? playlistName,
        IReadOnlyCollection<string>? trackUrls,
        IReadOnlyCollection<string>? queueItemIds,
        CancellationToken cancellationToken
    )
    {
        if (!PlaylistNameValidator.TryNormalize(playlistName, out var name))
        {
            return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.InvalidPlaylistName);
        }

        var urls = trackUrls?.ToArray();
        var identifiers = queueItemIds?.ToArray();

        if (urls is null
            || identifiers is null
            || urls.Length == 0
            || identifiers.Length != urls.Length)
        {
            return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.InvalidQueueSnapshot);
        }

        var parsedIdentifiers = new List<long>(identifiers.Length);

        foreach (var identifier in identifiers)
        {
            if (!long.TryParse(identifier, out var parsed) || parsed <= 0)
            {
                return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.InvalidQueueSnapshot);
            }

            parsedIdentifiers.Add(parsed);
        }

        var occurrences = await queueReader.GetSnapshotItemsAsync(guildId, parsedIdentifiers, cancellationToken);
        var lookup = occurrences.ToDictionary(occurrence => occurrence.Id);
        var tracks = new List<PlaylistTrackCreateRecord>(urls.Length);
        var duration = 0L;
        string? artwork = null;

        for (var index = 0; index < urls.Length; index++)
        {
            if (!lookup.TryGetValue(parsedIdentifiers[index], out var occurrence))
            {
                return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.QueueSnapshotUnavailable);
            }

            var decoded = decoder.TryDecode(occurrence.TrackIdentifier);

            if (decoded is null
                || !Uri.TryCreate(urls[index], UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrWhiteSpace(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || urls[index].Length > MaximumSnapshotValueLength
                || occurrence.TrackIdentifier.Length > MaximumSnapshotValueLength
                || !string.Equals(decoded.Uri, urls[index], StringComparison.Ordinal))
            {
                return new QueuePlaylistCreationResult(
                    QueuePlaylistCreationStatus.InvalidSnapshotTrack,
                    TrackNumber: index + 1
                );
            }

            tracks.Add(new PlaylistTrackCreateRecord(QueueTrackSource, occurrence.TrackIdentifier, urls[index]));
            duration += decoded.DurationSeconds;
            artwork ??= decoded.ArtworkUri;
        }

        try
        {
            var identifier = await playlistRepository.CreateSnapshotAsync(
                guildId,
                name,
                tracks,
                options.MaxPlaylistsPerGuild,
                options.MaxTracksPerPlaylist,
                cancellationToken
            );

            if (identifier is null)
            {
                return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.PlaylistLimitReached);
            }

            return new QueuePlaylistCreationResult(
                QueuePlaylistCreationStatus.Created,
                identifier,
                name,
                tracks.Count,
                (int)Math.Min(duration, int.MaxValue),
                artwork
            );
        }
        catch (UniqueConstraintConflictException)
        {
            return new QueuePlaylistCreationResult(QueuePlaylistCreationStatus.PlaylistAlreadyExists);
        }
    }
}
