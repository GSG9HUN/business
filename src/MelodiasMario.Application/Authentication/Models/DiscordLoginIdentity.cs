using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;

namespace MelodiasMario.Application.Authentication.Models;

/// <summary>Carries resolved Discord identity and memberships for mobile account synchronization.</summary>
public sealed record DiscordLoginIdentity(
    MobileAppUserUpsertRecord User,
    IReadOnlyCollection<DiscordLoginGuild> Guilds
);
