using MelodiasMario.Interface.Service.Persistence.Models.GuildBotStatus;
using MelodiasMario.Interface.Service.Persistence.Models.MobileApps;

namespace MelodiasMario.Application.Guilds.Models;

/// <summary>Pairs a persisted visible guild with its optional persisted bot presence.</summary>
public sealed record GuildSummary(MobileAppUserGuildRecord Guild, GuildBotStatusRecord? BotStatus);
