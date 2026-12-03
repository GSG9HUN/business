using DotNetEnv;

namespace API.Hosting.Configuration;

/// <summary>Preserves dotenv search order and no-clobber startup behavior.</summary>
internal static class DotEnvLoader
{
    /// <summary>Loads the first existing dotenv file without overriding environment values.</summary>
    internal static void Load()
    {
        foreach (var envPath in GetDotEnvCandidates())
        {
            if (!File.Exists(envPath))
            {
                continue;
            }

            Env.NoClobber()
                .Load(envPath);

            return;
        }
    }

    /// <summary>Enumerates current-directory ancestors before application-directory ancestors.</summary>
    private static IEnumerable<string> GetDotEnvCandidates()
    {
        foreach (var startDirectory in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(startDirectory);

            while (directory is not null)
            {
                yield return Path.Combine(directory.FullName, ApiStartupConstants.DotEnvFileName);
                directory = directory.Parent;
            }
        }
    }
}
