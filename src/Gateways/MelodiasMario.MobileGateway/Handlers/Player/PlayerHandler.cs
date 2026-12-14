using MelodiasMario.MobileGateway.Snapshots.Playback;
using HttpResults = Microsoft.AspNetCore.Http.Results;

namespace MelodiasMario.MobileGateway.Handlers.Player;

public static class PlayerHandler
{
    public static async Task<IResult> GetSnapshotAsync(
        HttpContext httpContext,
        IdentityClient identity,
        PlaybackSnapshotService playbackSnapshotService,
        CancellationToken cancellationToken)
    {
        var guildId = (ulong)httpContext.Items["guildId"]!;
        var (discordUserId, accessError) = await ApiUserContext.RequireGuildAccessAsync(httpContext, identity, guildId, cancellationToken);

        if (accessError is not null)
        {
            return accessError;
        }

        var snapshot = await playbackSnapshotService.GetSnapshotAsync(guildId, discordUserId, cancellationToken);
        return HttpResults.Ok(snapshot);
    }
}
