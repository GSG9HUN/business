using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Validates materialized tracks and command identity before invoking the owner's transactional operations.</summary>
public sealed class PlaylistTrackWriter(
    IPlaylistTrackRepository playlistTrackRepository,
    IPlaylistCommandSettlement playlistCommandSettlement
)
{
    private const int MaximumCommandLength = 128;
    private const int MaximumIdentifierLength = 1024;
    private const int MaximumSourceLength = 50;
    private const int MaximumUriLength = 1024;
    private const string AppendCommand = "addSong";
    private const string ImportCommand = "savePlaylist";

    /// <summary>Settles a previously dispatched command even when the caller's membership has expired.</summary>
    public Task<bool> SettleAsync(ulong guildId, string commandId, string type, CancellationToken cancellationToken)
    {
        if (commandId is null || type is not (AppendCommand or ImportCommand))
        {
            throw new InvalidPlaylistCommandException();
        }

        ValidateCommand(commandId);
        return playlistCommandSettlement.SettleAsync(guildId, commandId, type, cancellationToken);
    }

    /// <summary>Checks whether the append can proceed without resolving the provider track.</summary>
    public Task<TrackChange?> CheckAppendAsync(PlaylistMutationTarget target, string? commandId, CancellationToken cancellationToken)
    {
        ValidateCommand(commandId);
        return playlistTrackRepository.CheckAppendAsync(target, commandId, cancellationToken);
    }

    /// <summary>Applies the same name rules to import preflight and execution.</summary>
    public Task<TrackChange?> CheckImportAsync(ulong guildId, string name, string? commandId, CancellationToken cancellationToken)
    {
        ValidateCommand(commandId);
        return playlistTrackRepository.CheckImportAsync(guildId, NormalizeName(name), commandId, cancellationToken);
    }

    /// <summary>Appends a validated track to the expected playlist.</summary>
    public Task<TrackChange> AppendAsync(
        PlaylistMutationTarget target,
        PlaylistTrackInput? track,
        string? commandId,
        CancellationToken cancellationToken
    )
    {
        ValidateCommand(commandId);
        return playlistTrackRepository.AppendAsync(target, ValidateTrack(track), commandId, cancellationToken);
    }

    /// <summary>Rejects empty or partially invalid imports before entering the repository.</summary>
    public Task<TrackChange> ImportAsync(
        ulong guildId,
        string name,
        IEnumerable<PlaylistTrackInput?>? tracks,
        string? commandId,
        CancellationToken cancellationToken
    )
    {
        ValidateCommand(commandId);
        var normalizedName = NormalizeName(name);
        var validated = tracks?.Select(ValidateTrack)
            .ToArray();

        if (validated is not { Length: > 0 })
        {
            throw new InvalidPlaylistCommandException();
        }

        return playlistTrackRepository.ImportAsync(guildId, normalizedName, validated, commandId, cancellationToken);
    }

    /// <summary>Direct Discord writes may omit the command identifier.</summary>
    private static void ValidateCommand(string? commandId)
    {
        if (commandId is not null
            && (string.IsNullOrWhiteSpace(commandId) || commandId.Length > MaximumCommandLength))
        {
            throw new InvalidPlaylistCommandException();
        }
    }

    /// <summary>Resolves the canonical name used for both import operations.</summary>
    private static string NormalizeName(string name)
    {
        return PlaylistName.TryNormalize(name, out var normalized) ? normalized : throw new InvalidPlaylistCommandException();
    }

    /// <summary>Checks provider metadata without changing encoded identifiers or optional empty URIs.</summary>
    private static PlaylistTrackInput ValidateTrack(PlaylistTrackInput? track)
    {
        if (track is null
            || string.IsNullOrWhiteSpace(track.TrackIdentifier)
            || track.TrackIdentifier.Length > MaximumIdentifierLength
            || string.IsNullOrWhiteSpace(track.Source)
            || track.Source.Length > MaximumSourceLength
            || track.TrackUri is not { Length: <= MaximumUriLength })
        {
            throw new InvalidPlaylistCommandException();
        }

        return track;
    }
}
