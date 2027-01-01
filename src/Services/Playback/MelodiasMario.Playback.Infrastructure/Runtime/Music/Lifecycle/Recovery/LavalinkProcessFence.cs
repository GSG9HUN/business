using System.Globalization;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;

/// <summary>Local Docker volumes only. Each slot is shared by exactly one JVM and Playback.</summary>
public sealed class LavalinkProcessFence(string? root)
{
    internal string? DirectoryFor(Uri origin)
    {
        if (!OperatingSystem.IsLinux() || string.IsNullOrWhiteSpace(root))
        {
            return null;
        }

        return origin.GetLeftPart(UriPartial.Authority) switch
        {
            "http://lavalink:2333" => Path.Combine(root, "primary", "state"),
            "http://lavalink-backup:2333" => Path.Combine(root, "backup", "state"),
            _ => null
        };
    }

    // A read lock succeeds only after the JVM's exclusive POSIX lock has gone.
    // Never create a missing lifetime file: absence is not evidence of termination.
    private static (Guid Id, bool Released) Observe(string slot)
    {
        using var lifetime = File.Open(Path.Combine(slot, "lifetime"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(lifetime);

        var id = Guid.ParseExact(reader.ReadToEnd(), "D");

        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException();
        }

        try
        {
            lifetime.Lock(0, 1);
            return (id, true);
        }
        catch (IOException ex) when (ex.HResult is 11 or 13)
        {
            return (id, false);
        }
    }

    private static void Publish(string slot, string name, string value)
    {
        var path = Path.Combine(slot, name);
        var temporary = path + "." + Guid.NewGuid().ToString("N");

        try
        {
            File.WriteAllText(temporary, value);
            if (OperatingSystem.IsLinux())
            {
                File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    internal void Bind(NodeSession node, long epoch)
    {
        if (DirectoryFor(node.Origin) is not { } slot)
        {
            return;
        }

        var (id, released) = Observe(slot);

        if (released || IsRevoked(slot, id))
        {
            throw new IOException("Candidate Lavalink process is not live.");
        }

        Publish(slot, "owner", epoch.ToString(CultureInfo.InvariantCulture) + ":" + id.ToString("D"));
    }

    private static bool IsRevoked(string slot, Guid id)
    {
        var path = Path.Combine(slot, "revoke");
        return File.Exists(path) && File.ReadAllText(path) == id.ToString("D");
    }

    internal async Task<bool> RevokeAsync(NodeSession old, NodeSession next, long epoch, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var source = DirectoryFor(old.Origin);
        var target = DirectoryFor(next.Origin);

        if (source is null || target is null || source == target)
        {
            return false;
        }

        var binding = Path.Combine(source, "owner");

        if (!File.Exists(binding))
        {
            return false;
        }

        var fields = File.ReadAllText(binding).Split(':');

        if (fields.Length != 2 || fields[0] != epoch.ToString(CultureInfo.InvariantCulture)
            || !Guid.TryParseExact(fields[1], "D", out var expected))
        {
            return false;
        }

        var candidate = Observe(target);

        if (candidate.Released || IsRevoked(target, candidate.Id))
        {
            return false;
        }

        var current = Observe(source);

        if (current.Id == candidate.Id)
        {
            return false;
        }

        if (current.Id == expected && !current.Released)
        {
            ct.ThrowIfCancellationRequested();
            Publish(source, "revoke", expected.ToString("D"));
        }

        while (current.Id == expected && !current.Released)
        {
            await Task.Delay(100, ct);
            current = Observe(source);
        }

        ct.ThrowIfCancellationRequested();
        return Observe(target) == candidate && !IsRevoked(target, candidate.Id);
    }
}
