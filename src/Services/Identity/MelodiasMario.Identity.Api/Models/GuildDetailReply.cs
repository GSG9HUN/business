namespace MelodiasMario.Identity.Api.Models;

/// <summary>Numeric access decision and optional authorized membership.</summary>
internal sealed record GuildDetailReply(int Status, GuildReply? Membership);
