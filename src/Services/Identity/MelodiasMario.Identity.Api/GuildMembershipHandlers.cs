using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Guilds.UseCases;

namespace MelodiasMario.Identity.Api;

/// <summary>Handles guild membership requests and maps responses to the HTTP contract.</summary>
internal static class GuildMembershipHandlers
{
    /// <summary>Lists active guilds for the authenticated Playback host.</summary>
    internal static Task<ulong[]> ActiveGuildsAsync(
        GuildMembershipService guildMembershipService,
        CancellationToken cancellationToken
    )
    {
        return guildMembershipService.ActiveGuildsAsync(cancellationToken);
    }

    /// <summary>Starts a new membership generation.</summary>
    internal static async Task<IResult> BeginAsync(
        ulong guildId,
        GuildMembershipService guildMembershipService,
        CancellationToken cancellationToken
    )
    {
        var generation = await guildMembershipService.BeginAsync(guildId, cancellationToken);

        return generation is null ? Results.BadRequest() : Results.Ok(generation.Value);
    }

    /// <summary>Replaces the roster for the current generation.</summary>
    internal static async Task<IResult> ReplaceAsync(
        ulong guildId,
        long generation,
        GuildMembershipSnapshot snapshot,
        GuildMembershipService guildMembershipService,
        CancellationToken cancellationToken
    )
    {
        var roster = new GuildRoster(snapshot.Name, snapshot.IconHash, snapshot.OwnerId, snapshot.PermissionsByUser);
        var outcome = await guildMembershipService.ReplaceAsync(guildId, generation, roster, cancellationToken);

        return ToResult(outcome);
    }

    /// <summary>Removes a roster for the specified generation.</summary>
    internal static async Task<IResult> RemoveAsync(
        ulong guildId,
        long generation,
        GuildMembershipService guildMembershipService,
        CancellationToken cancellationToken
    )
    {
        var outcome = await guildMembershipService.RemoveAsync(guildId, generation, cancellationToken);

        return ToResult(outcome);
    }

    /// <summary>Preserves the distinction between malformed input and a conflicting generation.</summary>
    private static IResult ToResult(RosterWriteStatus status)
    {
        return status switch
        {
            RosterWriteStatus.Applied => Results.NoContent(),
            RosterWriteStatus.Invalid => Results.BadRequest(),
            RosterWriteStatus.Superseded => Results.Conflict(),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };
    }
}
