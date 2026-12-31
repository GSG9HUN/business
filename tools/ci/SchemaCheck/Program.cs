using Microsoft.EntityFrameworkCore;

namespace SchemaCheck;

/// <summary>Checks EF model snapshots without connecting to any service database.</summary>
internal static class Program
{
    /// <summary>Reports every model that differs from its reviewed baseline and fails the build on drift.</summary>
    public static int Main()
    {
        using var identity = new IdentityDbContextFactory().CreateDbContext([]);
        using var playlists = new PlaylistDbContextFactory().CreateDbContext([]);
        using var playback = new PlaybackDbContextFactory().CreateDbContext([]);
        using var commands = new PlaybackCommandDbContextFactory().CreateDbContext([]);
        DbContext[] contexts = [identity, playlists, playback, commands];
        var failed = false;

        foreach (var context in contexts)
        {
            var name = context.GetType().Name;

            if (context.Database.HasPendingModelChanges())
            {
                Console.Error.WriteLine($"{name}: pending model changes. Review the service SQL migration and refresh the snapshot.");
                failed = true;
            }
            else
            {
                Console.WriteLine($"{name}: model matches snapshot.");
            }
        }

        return failed ? 1 : 0;
    }
}
