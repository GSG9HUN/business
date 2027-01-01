using MelodiasMario.Identity.Core.Constants;
using MelodiasMario.Identity.Core.Guilds.Models;

namespace MelodiasMario.Identity.Core.Guilds.UseCases;

/// <summary>Validates bot installation changes before allowing a generation to be consumed.</summary>
public sealed class GuildMembershipService(IGuildMembershipStore guildMembershipStore)
{
    private const long FirstGeneration = 1;
    private const int MaximumNameLength = 100;
    private const int MaximumIconHashLength = 100;

    /// <summary>Lists installations for reconciliation with the Discord host.</summary>
    public Task<ulong[]> ActiveGuildsAsync(CancellationToken cancellationToken)
    {
        return guildMembershipStore.ActiveGuildsAsync(cancellationToken);
    }

    /// <summary>Returns no generation for an invalid guild identifier.</summary>
    public async Task<long?> BeginAsync(ulong guildId, CancellationToken cancellationToken)
    {
        return guildId == AppConstants.InvalidId ? null : await guildMembershipStore.BeginAsync(guildId, cancellationToken);
    }

    /// <summary>Rejects incomplete rosters before attempting the fenced replacement.</summary>
    public async Task<RosterWriteStatus> ReplaceAsync(
        ulong guildId,
        long generation,
        GuildRoster roster,
        CancellationToken cancellationToken
    )
    {
        if (guildId == AppConstants.InvalidId || generation < FirstGeneration || roster.OwnerId == AppConstants.InvalidId
            || string.IsNullOrWhiteSpace(roster.Name)
            || roster.Name.Length > MaximumNameLength
            || roster.IconHash?.Length > MaximumIconHashLength
            || roster.PermissionsByUser is not { Count: > 0 }
            || roster.PermissionsByUser.ContainsKey(AppConstants.InvalidId)
            || !roster.PermissionsByUser.ContainsKey(roster.OwnerId))
        {
            return RosterWriteStatus.Invalid;
        }

        var applied = await guildMembershipStore.ReplaceAsync(
            guildId,
            generation,
            roster.Name,
            roster.IconHash,
            roster.OwnerId,
            roster.PermissionsByUser,
            cancellationToken
        );

        return applied ? RosterWriteStatus.Applied : RosterWriteStatus.Superseded;
    }

    /// <summary>Removes a bot installation only for a valid current generation.</summary>
    public async Task<RosterWriteStatus> RemoveAsync(ulong guildId, long generation, CancellationToken cancellationToken)
    {
        if (guildId == AppConstants.InvalidId || generation < FirstGeneration)
        {
            return RosterWriteStatus.Invalid;
        }

        var applied = await guildMembershipStore.RemoveAsync(guildId, generation, cancellationToken);

        return applied ? RosterWriteStatus.Applied : RosterWriteStatus.Superseded;
    }
}
