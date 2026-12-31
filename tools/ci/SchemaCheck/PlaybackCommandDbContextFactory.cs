using MelodiasMario.Playback.Host.BotCommands;
using Microsoft.EntityFrameworkCore.Design;

namespace SchemaCheck;

/// <summary>Exposes the PlaybackCommandDbContext model to EF tooling without starting the application.</summary>
public sealed class PlaybackCommandDbContextFactory : IDesignTimeDbContextFactory<PlaybackCommandDbContext>
{
    /// <inheritdoc />
    public PlaybackCommandDbContext CreateDbContext(string[] args)
    {
        return new PlaybackCommandDbContext(ModelOptions.Create<PlaybackCommandDbContext>());
    }
}
