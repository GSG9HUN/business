using System.Globalization;
using MelodiasMario.Playback.Core.MusicSettings.Models;
using MelodiasMario.Playback.Core.Playback.Internal;

namespace MelodiasMario.Playback.Core.MusicSettings.UseCases;

/// <summary>Revalidates the live actor and current entitlement on the execution side of the durable queue.</summary>
public sealed class UpdateGuildSettingsUseCase(
    IGuildSettingsAccess discord,
    IGuildPremiumAccess premium,
    IMusicSettingsRepository musicSettingsRepository,
    SkipVoting skipVoting)
{
    public async Task<string?> ExecuteAsync(ulong guildId, ulong userId, GuildSettingsChange change,
        Func<bool, CancellationToken, Task<string?>>? setPersistentAsync, Action<ulong>? invalidateAutoplay,
        CancellationToken cancellationToken)
    {
        if (!change.IsWellFormed())
        {
            return "InvalidGuildSettings";
        }

        try
        {
            var access = await discord.ReadAsync(guildId, userId, cancellationToken);
            if (access.Validate(change) is { } error)
            {
                return error;
            }

            if (!await premium.IsPremiumAsync(guildId, userId, cancellationToken))
            {
                return "PremiumRequired";
            }
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // An outage cannot authorize a change. Never retry a dispatched mutation here.
            return "GuildSettingsUnavailable";
        }

        cancellationToken.ThrowIfCancellationRequested();
        switch (change.Setting)
        {
            case "voteSkip":
                await musicSettingsRepository.SetVoteSkipAsync(guildId, change.Enabled!.Value, cancellationToken);
                skipVoting.Forget(guildId);
                break;
            case "djRole":
                var role = change.RoleId is null ? (ulong?)null : ulong.Parse(change.RoleId, CultureInfo.InvariantCulture);
                await musicSettingsRepository.SetDjRoleAsync(guildId, role, cancellationToken);
                break;
            case "persistent" when setPersistentAsync is not null:
                return await setPersistentAsync(change.Enabled!.Value, cancellationToken);
            case "autoplay" when invalidateAutoplay is not null:
                await musicSettingsRepository.SetAutoplayAsync(guildId, change.Enabled!.Value, cancellationToken);
                invalidateAutoplay(guildId);
                break;
            default:
                return "InvalidGuildSettings";
        }

        return null;
    }
}
