using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Core.Playlists;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace MelodiasMario.Playlists.Api.Features.Catalog;

/// <summary>Accepts materialized provider results. Only Playback dispatches durable operations.</summary>
internal static class PlaylistCatalogEndpoints
{
    internal static void MapCatalog(this RouteGroupBuilder guild)
    {
        var routes = guild.MapGroup("/playlists");

        routes.MapGet("", async (ulong guildId, GetPlaylistsUseCase getPlaylistsUseCase, CancellationToken ct) =>
            Results.Ok(await getPlaylistsUseCase.ExecuteAsync(guildId, ct)));

        routes.MapPost("", async (ulong guildId, CreatePlaylistRequest request,
            CreatePlaylistUseCase createPlaylistUseCase, CancellationToken ct) =>
        {
            var result = await createPlaylistUseCase.ExecuteAsync(guildId, request.Name, ct);
            return Results.Ok(new PlaylistWriteReply(result.Status.ToString(), result.PlaylistId));
        });

        routes.MapPut("/{id:long}/name", async (ulong guildId, long id, RenamePlaylistRequest request,
            RenamePlaylistUseCase renamePlaylistUseCase, CancellationToken ct) =>
        {
            var status = await renamePlaylistUseCase.ExecuteAsync(Target(guildId, id, request.ExpectedName), request.Name, ct);
            return Results.Ok(new PlaylistWriteReply(status.ToString()));
        });

        routes.MapPut("/{id:long}/artwork", async (ulong guildId, long id, ArtworkRequest request,
            SetPlaylistArtworkUseCase setPlaylistArtworkUseCase, CancellationToken ct) =>
        {
            var status = await setPlaylistArtworkUseCase.ExecuteAsync(new PlaylistMutationTarget(guildId, id), request.ArtworkUri, ct);
            return Results.Ok(new PlaylistWriteReply(status.ToString()));
        });

        routes.MapDelete("/{id:long}", async (ulong guildId, long id, string? expectedName,
            DeletePlaylistUseCase deletePlaylistUseCase, CancellationToken ct) =>
        {
            var status = await deletePlaylistUseCase.ExecuteAsync(Target(guildId, id, expectedName), ct);
            return Results.Ok(new PlaylistWriteReply(status.ToString()));
        });

        routes.MapDelete("/{id:long}/tracks/{position:int}", async (ulong guildId, long id, int position, string? expectedName,
            RemovePlaylistTrackUseCase removePlaylistTrackUseCase, CancellationToken ct) =>
        {
            var status = await removePlaylistTrackUseCase.ExecuteAsync(Target(guildId, id, expectedName), position, ct);
            return Results.Ok(new PlaylistWriteReply(status.ToString()));
        });

        var playback = routes.MapGroup("").AddEndpointFilter(async (context, next) =>
        {
            if (!context.HttpContext.User.HasClaim("iss", "playback"))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            return await next(context);
        });

        playback.MapPost("/{id:long}/tracks", AppendAsync);
        playback.MapPost("/import", ImportAsync);
        playback.MapGet("/{id:long}/append-check", async (ulong guildId, long id, string? expectedName, string? commandId,
            IPlaylistTrackRepository playlistTrackRepository, CancellationToken ct) =>
        {
            if (!ValidCommand(commandId))
            {
                return Results.BadRequest();
            }

            var result = await playlistTrackRepository.CheckAppendAsync(new PlaylistMutationTarget(guildId, id, expectedName), commandId, ct);
            return Reply(result);
        });
        playback.MapGet("/import-check", async (ulong guildId, string name, string? commandId,
            IPlaylistTrackRepository playlistTrackRepository, CancellationToken ct) =>
        {
            if (!ValidCommand(commandId) || !PlaylistName.TryNormalize(name, out var normalized))
            {
                return Results.BadRequest();
            }

            return Reply(await playlistTrackRepository.CheckImportAsync(guildId, normalized, commandId, ct));
        });
    }

    private static async Task<IResult> AppendAsync(ulong guildId, long id, AppendRequest request,
        IPlaylistTrackRepository playlistTrackRepository, CancellationToken ct)
    {
        if (!ValidCommand(request.CommandId) || !ValidTrack(request.Track))
        {
            return Results.BadRequest();
        }

        var target = new PlaylistMutationTarget(guildId, id, request.ExpectedName);
        return Reply(await playlistTrackRepository.AppendAsync(target, Map(request.Track), request.CommandId, ct));
    }

    private static async Task<IResult> ImportAsync(ulong guildId, ImportRequest request,
        IPlaylistTrackRepository playlistTrackRepository, CancellationToken ct)
    {
        if (!ValidCommand(request.CommandId) || !PlaylistName.TryNormalize(request.Name, out var name)
            || request.Tracks is not { Length: > 0 } || !request.Tracks.All(ValidTrack))
        {
            return Results.BadRequest();
        }

        var tracks = request.Tracks.Select(Map).ToArray();
        return Reply(await playlistTrackRepository.ImportAsync(guildId, name, tracks, request.CommandId, ct));
    }

    private static bool ValidCommand(string? id) => id is null || (!string.IsNullOrWhiteSpace(id) && id.Length <= 128);

    private static bool ValidTrack(EncodedTrack? track) =>
        track is not null && !string.IsNullOrWhiteSpace(track.Identifier) && track.Identifier.Length <= 1024
        && !string.IsNullOrWhiteSpace(track.Source) && track.Source.Length <= 50 && track.Url is { Length: <= 1024 };

    private static PlaylistTrackInput Map(EncodedTrack track) => new(track.Source, track.Identifier, track.Url);

    private static PlaylistReference<PlaylistMutationTarget> Target(ulong guildId, long id, string? expectedName) =>
        new PlaylistReference<PlaylistMutationTarget>.Resolved(new PlaylistMutationTarget(guildId, id, expectedName));

    private static IResult Reply(TrackChange? result) => result is null
        ? Results.NoContent()
        : Results.Ok(new PlaylistWriteReply(result.Status.ToString(), SavedCount: result.SavedCount));
}
