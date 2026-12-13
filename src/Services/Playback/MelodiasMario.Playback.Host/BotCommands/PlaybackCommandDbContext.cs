using DC_bot.Configurations.BotControl;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Maps the existing command table. Schema changes still belong to BotDbContext until cutover.</summary>
public sealed class PlaybackCommandDbContext(DbContextOptions<PlaybackCommandDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new BotControlCommandsConfiguration());
}
