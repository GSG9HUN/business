namespace MelodiasMario.Identity.Core.Guilds.Models;

/// <summary>
/// A guild lookup outcome. The membership is returned only after access is allowed.
/// </summary>
public sealed record GuildLookupResult(GuildAccessStatus Status, GuildMembership? Membership);
