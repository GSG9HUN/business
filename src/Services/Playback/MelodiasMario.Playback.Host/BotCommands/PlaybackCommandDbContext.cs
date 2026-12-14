using MelodiasMario.Playback.Persistence.BotCommands;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Host.BotCommands;

/// <summary>Maps the existing command table. Owner deployments provision it from the Playback SQL baseline.</summary>
public sealed class PlaybackCommandDbContext(DbContextOptions<PlaybackCommandDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new BotControlCommandsConfiguration());
}
