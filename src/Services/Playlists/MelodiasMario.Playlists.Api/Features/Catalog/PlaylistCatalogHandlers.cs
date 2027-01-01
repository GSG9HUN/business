using System.IdentityModel.Tokens.Jwt;
using MelodiasMario.InternalHttp.Constants;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Replies = MelodiasMario.Playlists.Contracts.ReadModels;

namespace MelodiasMario.Playlists.Api.Features.Catalog;

/// <summary>Handles playlist catalog requests and maps responses to the HTTP contract.</summary>
internal static class PlaylistCatalogHandlers
{
    /// <summary>Lists playlists for an authorized guild.</summary>
    internal static async Task<IResult> ListAsync(
        ulong guildId,
        GetPlaylistsUseCase getPlaylistsUseCase,
        CancellationToken ct
    )
    {
        var playlists = await getPlaylistsUseCase.ExecuteAsync(guildId, ct);
        return Results.Ok(playlists.Select(playlist => new Replies.PlaylistSummary(
            playlist.Id,
            playlist.GuildId,
            playlist.Name,
            playlist.TrackCount,
            playlist.ArtworkUri
        )));
    }

    /// <summary>Looks up a playlist by name.</summary>
    internal static async Task<IResult> MetadataAsync(
        ulong guildId,
        string name,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken ct
    )
    {
        var item = await playlistCatalogService.FindAsync(guildId, name, ct);
        return item is null ? Results.NotFound() : Results.Ok(MapMetadata(item));
    }

    /// <summary>Reads tracks for the requested playlists.</summary>
    internal static async Task<IResult> TracksAsync(
        ulong guildId,
        long[] ids,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken ct
    )
    {
        var tracks = await playlistCatalogService.ReadTracksAsync(guildId, ids, ct);
        return Results.Ok(tracks.Select(track => new Replies.PlaylistTrack(
            track.Id,
            track.PlaylistId,
            track.OrderNumber,
            track.Source,
            track.TrackIdentifier,
            track.TrackUri
        )));
    }

    /// <summary>Creates a playlist in the authorized guild.</summary>
    internal static async Task<IResult> CreateAsync(
        ulong guildId,
        CreatePlaylistRequest request,
        CreatePlaylistUseCase createPlaylistUseCase,
        CancellationToken ct
    )
    {
        var result = await createPlaylistUseCase.ExecuteAsync(guildId, request.Name, ct);
        return Results.Ok(new PlaylistWriteReply(result.Status.ToString(), result.PlaylistId));
    }

    /// <summary>Renames the selected playlist.</summary>
    internal static async Task<IResult> RenameAsync(
        ulong guildId,
        long id,
        RenamePlaylistRequest request,
        RenamePlaylistUseCase renamePlaylistUseCase,
        CancellationToken ct
    )
    {
        var status = await renamePlaylistUseCase.ExecuteAsync(Target(guildId, id, request.ExpectedName), request.Name, ct);
        return Results.Ok(new PlaylistWriteReply(status.ToString()));
    }

    /// <summary>Updates playlist artwork.</summary>
    internal static async Task<IResult> ArtworkAsync(
        ulong guildId,
        long id,
        ArtworkRequest request,
        SetPlaylistArtworkUseCase setPlaylistArtworkUseCase,
        CancellationToken ct
    )
    {
        var target = new PlaylistMutationTarget(guildId, id, request.ExpectedName);
        var status = await setPlaylistArtworkUseCase.ExecuteAsync(target, request.ArtworkUri, ct);
        return Results.Ok(new PlaylistWriteReply(status.ToString()));
    }

    /// <summary>Deletes the selected playlist.</summary>
    internal static async Task<IResult> DeleteAsync(
        ulong guildId,
        long id,
        string? expectedName,
        DeletePlaylistUseCase deletePlaylistUseCase,
        CancellationToken ct
    )
    {
        var status = await deletePlaylistUseCase.ExecuteAsync(Target(guildId, id, expectedName), ct);
        return Results.Ok(new PlaylistWriteReply(status.ToString()));
    }

    /// <summary>Removes a track at the specified position.</summary>
    internal static async Task<IResult> RemoveTrackAsync(
        ulong guildId,
        long id,
        int position,
        string? expectedName,
        RemovePlaylistTrackUseCase removePlaylistTrackUseCase,
        CancellationToken ct
    )
    {
        var status = await removePlaylistTrackUseCase.ExecuteAsync(Target(guildId, id, expectedName), position, ct);
        return Results.Ok(new PlaylistWriteReply(status.ToString()));
    }

    /// <summary>Restricts command settlement to delegated mobile playback calls.</summary>
    internal static async Task<IResult> SettleAsync(
        ulong guildId,
        SettleCommandRequest request,
        HttpContext http,
        PlaylistTrackWriter playlistTrackWriter,
        CancellationToken ct
    )
    {
        if (!http.User.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobilePlayback)
            || !InternalAuthentication.HasDelegatedGuild(http.User, guildId))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var committed = await playlistTrackWriter.SettleAsync(guildId, request.CommandId, request.Type, ct);
        return Results.Ok(new SettleCommandReply(committed));
    }

    /// <summary>Accepts a mobile subject without a delegated guild for the initial metadata lookup.</summary>
    internal static async Task<IResult> ResolveMobileAsync(
        long id,
        HttpContext http,
        PlaylistCatalogService playlistCatalogService,
        CancellationToken ct
    )
    {
        var caller = http.User;
        var subjects = caller.FindAll(JwtRegisteredClaimNames.Sub)
            .ToArray();

        if (!caller.HasClaim(JwtRegisteredClaimNames.Iss, InternalServiceNames.MobileGateway)
            || subjects.Length != AppConstants.SingleValueCount
            || caller.HasClaim(claim => claim.Type is InternalTokenIssuer.ActorClaim or InternalTokenIssuer.GuildClaim)
            || !ulong.TryParse(subjects[0].Value, out var userId)
            || userId == AppConstants.InvalidId)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var playlist = await playlistCatalogService.ResolveMobileAsync(id, userId, ct);
        return playlist is null ? Results.NotFound() : Results.Ok(MapMetadata(playlist));
    }

    /// <summary>Maps the append preflight result, including the no-content success case.</summary>
    internal static async Task<IResult> CheckAppendAsync(
        ulong guildId,
        long id,
        string? expectedName,
        string? commandId,
        PlaylistTrackWriter playlistTrackWriter,
        CancellationToken ct
    )
    {
        var target = new PlaylistMutationTarget(guildId, id, expectedName);
        return Reply(await playlistTrackWriter.CheckAppendAsync(target, commandId, ct));
    }

    /// <summary>Maps the import preflight result to the playback contract.</summary>
    internal static async Task<IResult> CheckImportAsync(
        ulong guildId,
        string name,
        string? commandId,
        PlaylistTrackWriter playlistTrackWriter,
        CancellationToken ct
    )
    {
        return Reply(await playlistTrackWriter.CheckImportAsync(guildId, name, commandId, ct));
    }

    /// <summary>Maps a single materialized track for the owner.</summary>
    internal static async Task<IResult> AppendAsync(
        ulong guildId,
        long id,
        AppendRequest request,
        PlaylistTrackWriter playlistTrackWriter,
        CancellationToken ct
    )
    {
        var target = new PlaylistMutationTarget(guildId, id, request.ExpectedName);
        return Reply(await playlistTrackWriter.AppendAsync(target, Map(request.Track), request.CommandId, ct));
    }

    /// <summary>Maps a batch without filtering malformed tracks before validation.</summary>
    internal static async Task<IResult> ImportAsync(
        ulong guildId,
        ImportRequest request,
        PlaylistTrackWriter playlistTrackWriter,
        CancellationToken ct
    )
    {
        var tracks = request.Tracks?.Select(Map);
        return Reply(await playlistTrackWriter.ImportAsync(guildId, request.Name, tracks, request.CommandId, ct));
    }

    /// <summary>Preserves null elements so the entire batch can be rejected.</summary>
    private static PlaylistTrackInput? Map(EncodedTrack? track) =>
        track is null ? null : new PlaylistTrackInput(track.Source, track.Identifier, track.Url);

    /// <summary>Exposes only the fields in the metadata contract.</summary>
    private static Replies.PlaylistMetadata MapMetadata(PlaylistMetadata playlist) =>
        new(playlist.Id, playlist.GuildId, playlist.Name, playlist.ArtworkUri);

    /// <summary>Identifies the playlist and its optional expected name for a mutation.</summary>
    private static PlaylistReference<PlaylistMutationTarget> Target(ulong guildId, long id, string? expectedName) =>
        new PlaylistReference<PlaylistMutationTarget>.Resolved(new PlaylistMutationTarget(guildId, id, expectedName));

    /// <summary>Translates an absent or completed playlist track change.</summary>
    private static IResult Reply(TrackChange? result) => result is null
        ? Results.NoContent()
        : Results.Ok(new PlaylistWriteReply(result.Status.ToString(), SavedCount: result.SavedCount));
}
