namespace MelodiasMario.Identity.Core.Authentication.Models;

/// <summary>
/// The profile and visible guilds acquired through a successful Discord OAuth exchange.
/// </summary>
public sealed record DiscordLoginIdentity(
    DiscordLoginUser User,
    IReadOnlyList<DiscordLoginGuild> Guilds);
