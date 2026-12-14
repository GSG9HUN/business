using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Playback.Host.Owner;

namespace DC_bot.Startup;

internal sealed class SharedGuildInitializer(IGuildRepository guilds) : IPlaybackGuildInitializer
{
    public Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken) =>
        guilds.EnsureGuildExistsAsync(guildId, cancellationToken);
}
