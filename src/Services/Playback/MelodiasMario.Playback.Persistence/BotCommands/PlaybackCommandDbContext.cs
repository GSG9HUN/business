using System.Text.Json;
using MelodiasMario.Playback.Persistence.Database.Configurations;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.BotCommands;

/// <summary>Maps commands and realtime streams for the HTTP owner. Deployment provisions all tables.</summary>
public sealed class PlaybackCommandDbContext(DbContextOptions<PlaybackCommandDbContext> options) : DbContext(options)
{
    /// <summary>Invokes the existing projection function with its database-side expiration checks.</summary>
    [DbFunction("apply_playback_grants", Schema = "public")]
    internal static string? ApplyGrants(JsonDocument snapshot) => throw new NotSupportedException();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurePostgreSql();
        modelBuilder.ApplyConfiguration(new BotControlCommandsConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackStreamConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackStreamVersionConfiguration());
        modelBuilder.ApplyConfiguration(new PlaybackOutboxConfiguration());
    }
}
