namespace MelodiasMario.Identity.Core.Guilds;

/// <summary>Fences roster writes by the generation issued for one guild installation.</summary>
public interface IGuildMembershipStore
{
    /// <summary>Lists all guilds where the bot is present.</summary>
    Task<ulong[]> ActiveGuildsAsync(CancellationToken cancellationToken);

    /// <summary>Reserves the next generation, superseding any outstanding snapshot.</summary>
    Task<long> BeginAsync(ulong guildId, CancellationToken cancellationToken);

    /// <summary>Clears the roster only if the generation is still current.</summary>
    Task<bool> RemoveAsync(ulong guildId, long generation, CancellationToken cancellationToken);

    /// <summary>Consumes the current generation and reconciles registered users in one transaction.</summary>
    Task<bool> ReplaceAsync(
        ulong guildId,
        long generation,
        string name,
        string? iconHash,
        ulong ownerId,
        IReadOnlyDictionary<ulong, ulong> permissionsByUser,
        CancellationToken cancellationToken
    );
}
