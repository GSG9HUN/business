using System.Xml.Linq;
using Xunit;

namespace MelodiasMario.ArchitectureTests;

public sealed class ProjectDependencyTests
{
    private static readonly string RepositoryRoot = FindRepositoryRoot();
    private static readonly string[] ServiceOwners = { "Playback", "Playlists", "Discovery", "Identity" };

    [Fact]
    public void MobileRealtimeNamesMatchThePublishedContract()
    {
        var mobilePath = Path.Combine(
            RepositoryRoot,
            "MobileApp/core/model/src/commonMain/kotlin/com/dc/melodiasmario/core/model/realtime/MobileRealtimeEventNames.kt"
        );

        var mobileSource = File.ReadAllText(mobilePath);

        var mobileEvents = System.Text.RegularExpressions.Regex
            .Matches(
                mobileSource,
                "const\\s+val\\s+\\w+\\s*(?::\\s*String)?\\s*=\\s*\"([^\"]+)\""
            )
            .Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(mobileEvents);

        var sourceFiles = new[]
        {
            "src/Gateways/MelodiasMario.MobileGateway/Realtime/Publishing/MobileRealtimeEventNames.cs",
            "src/Services/Playback/MelodiasMario.Playback.Core/Queue/QueueEventNames.cs",
            "src/Services/Playback/MelodiasMario.Playback.Core/BotCommands/MobileRealtimeEventNames.cs"
        };

        var excludedEvents = new HashSet<string>(
            StringComparer.Ordinal
        )
        {
            "SessionRefreshRequired",
            "SessionRevoked",
            "ProfileUpdated"
        };

        foreach (var sourceFile in sourceFiles)
        {
            var source = File.ReadAllText(
                Path.Combine(RepositoryRoot, sourceFile)
            );

            var backendEvents = System.Text.RegularExpressions.Regex
                .Matches(
                    source,
                    "const\\s+string\\s+\\w+\\s*=\\s*\"([^\"]+)\"\\s*;"
                )
                .Select(match => match.Groups[1].Value)
                .Where(eventName => !excludedEvents.Contains(eventName))
                .ToArray();

            Assert.NotEmpty(backendEvents);

            foreach (var eventName in backendEvents)
            {
                Assert.True(
                    mobileEvents.Contains(eventName),
                    $"Missing mobile realtime event '{eventName}' from '{sourceFile}'."
                );
            }
        }
    }

    [Fact]
    public void OnlyTheServiceSolutionAndItsProjectRootsRemain()
    {
        var solution = Assert.Single(Directory.EnumerateFiles(RepositoryRoot, "*.sln"));
        Assert.Equal("MelodiasMario.sln", Path.GetFileName(solution));
        foreach (var root in new[] { "API", "DC bot", "DC bot.Contracts", "DC bot.Persistence", "DC bot tests" })
        {
            var directory = Path.Combine(RepositoryRoot, root);
            if (Directory.Exists(directory))
            {
                var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                    .Where(file => !Path.GetRelativePath(directory, file).Split(Path.DirectorySeparatorChar)
                        .Any(part => part is "bin" or "obj"));
                Assert.DoesNotContain(files, file => Path.GetExtension(file) is ".cs" or ".csproj" || Path.GetFileName(file) == "Dockerfile");
            }
        }

        foreach (var line in File.ReadLines(solution).Where(line => line.Contains(".csproj", StringComparison.OrdinalIgnoreCase)))
        {
            var path = line.Split('"')[5].Replace('\\', '/');
            Assert.True(path.StartsWith("src/", StringComparison.Ordinal) || path.StartsWith("tests/", StringComparison.Ordinal), path);
            Assert.True(File.Exists(Path.Combine(RepositoryRoot, path)), path);
        }
    }

    [Fact]
    public void PlaybackOwnerDeploymentUsesTheIndependentHost()
    {
        const string manifest = "docker-compose.yaml";
        const string dockerfile = "src/Services/Playback/MelodiasMario.Playback.Host/Dockerfile";
        var compose = File.ReadAllText(Path.Combine(RepositoryRoot, manifest));
        Assert.Contains("dockerfile: " + dockerfile, compose);
        Assert.DoesNotContain("DC bot/Dockerfile", compose);
        var image = File.ReadAllText(Path.Combine(RepositoryRoot, dockerfile));
        Assert.Contains("MelodiasMario.Playback.Host.dll", image);
        Assert.DoesNotContain("DC bot", image);
    }

    [Fact]
    public void ServiceTestsAndRoutingProbesReferenceOnlyProductionProjects()
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryRoot, "MelodiasMario.sln"));
        foreach (var owner in ServiceOwners)
        {
            var name = $"MelodiasMario.{owner}.Tests.csproj";
            Assert.True(File.Exists(Path.Combine(RepositoryRoot, "tests", owner, name)));
            Assert.Contains(name, solution);
        }

        var projects = Directory.EnumerateFiles(Path.Combine(RepositoryRoot, "tests"), "*.csproj", SearchOption.AllDirectories);
        foreach (var project in projects)
        {
            foreach (var reference in XDocument.Load(project).Descendants("ProjectReference"))
            {
                var path = Path.GetRelativePath(RepositoryRoot, ResolveProjectReference(project, reference));
                Assert.StartsWith("src" + Path.DirectorySeparatorChar, path);
            }
        }
    }

    [Fact]
    public void EveryServiceHasItsOwnProjects()
    {
        foreach (var owner in ServiceOwners)
        {
            foreach (var layer in GetServiceLayers(owner))
            {
                var name = $"MelodiasMario.{owner}.{layer}";
                var path = Path.Combine(RepositoryRoot, "src", "Services", owner, name, $"{name}.csproj");

                Assert.True(File.Exists(path), $"Missing service project: {path}");
            }
        }

        var gatewayProject = Path.Combine(
            RepositoryRoot,
            "src",
            "Gateways",
            "MelodiasMario.MobileGateway",
            "MelodiasMario.MobileGateway.csproj");

        Assert.True(File.Exists(gatewayProject));
    }

    [Fact]
    public void AllProductionProjectsAreInTheSolution()
    {
        var solutionPath = Path.Combine(RepositoryRoot, "MelodiasMario.sln");
        var solution = File.ReadAllText(solutionPath).Replace('\\', '/');

        foreach (var project in GetProductionProjects())
        {
            var relativePath = Path.GetRelativePath(RepositoryRoot, project).Replace('\\', '/');

            Assert.True(
                solution.Contains("\"" + relativePath + "\"", StringComparison.Ordinal),
                $"Project missing from MelodiasMario.sln: {relativePath}");
        }
    }

    [Fact]
    public void CoreAndContractsDoNotReferenceTechnologyOrOtherProjects()
    {
        foreach (var project in GetProductionProjects())
        {
            var (_, layer) = DescribeProject(project);

            if (layer is not ("Core" or "Contracts"))
            {
                continue;
            }

            var xml = XDocument.Load(project);

            Assert.Equal("Microsoft.NET.Sdk", (string?)xml.Root?.Attribute("Sdk"));

            var dependencies = xml.Descendants()
                .Where(element => element.Name.LocalName is
                    "ProjectReference" or "PackageReference" or "FrameworkReference" or "Reference" or "Import");

            foreach (var dependency in dependencies)
            {
                Assert.Fail($"Unexpected dependency in isolated {layer} project {project}: {dependency}");
            }
        }
    }

    [Fact]
    public void GatewayHasNoDatabaseOrMediaSdkDependencies()
    {
        var gateway = GetProductionProjects().Single(project => DescribeProject(project).Layer == "Gateway");
        var references = XDocument.Load(gateway).Descendants("PackageReference");
        foreach (var reference in references)
        {
            var name = (string?)reference.Attribute("Include") ?? "";
            Assert.DoesNotContain(new[] { "Npgsql", "Microsoft.EntityFrameworkCore", "DSharpPlus", "Lavalink4NET" },
                prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void ReferencesRespectServiceOwnership()
    {
        var knownProjects = GetProductionProjects().ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var project in knownProjects)
        {
            var (owner, layer) = DescribeProject(project);
            var projectReferences = XDocument.Load(project).Descendants()
                .Where(element => element.Name.LocalName == "ProjectReference");

            foreach (var reference in projectReferences)
            {
                var target = ResolveProjectReference(project, reference);

                Assert.True(
                    knownProjects.Contains(target),
                    $"Reference outside new service graph: {project} -> {target}");

                var (targetOwner, targetLayer) = DescribeProject(target);

                Assert.True(
                    IsAllowed(owner, layer, targetOwner, targetLayer),
                    $"Forbidden dependency: {project} -> {target}");
            }
        }
    }

    [Theory]
    [InlineData("Playback", "Core", "Playback", "Infrastructure", false)]
    [InlineData("Playback", "Host", "Identity", "Core", false)]
    [InlineData("Playback", "Infrastructure", "Identity", "Contracts", true)]
    [InlineData("Playlists", "Persistence", "Playback", "Persistence", false)]
    [InlineData("Playlists", "Persistence", "Playlists", "Core", true)]
    [InlineData("MobileGateway", "Gateway", "Playback", "Contracts", true)]
    [InlineData("MobileGateway", "Gateway", "Playback", "Host", false)]
    [InlineData("Identity", "Api", "Identity", "Infrastructure", true)]
    [InlineData("Playback", "Core", "InternalHttp", "Technical", false)]
    [InlineData("Playback", "Persistence", "InternalHttp", "Technical", false)]
    [InlineData("Playback", "Host", "InternalHttp", "Technical", true)]
    [InlineData("InternalHttp", "Technical", "Identity", "Contracts", false)]
    public void DependencyPolicyExamples(
        string owner,
        string layer,
        string targetOwner,
        string targetLayer,
        bool expected)
    {
        var actual = IsAllowed(owner, layer, targetOwner, targetLayer);

        Assert.Equal(expected, actual);
    }

    private static bool IsAllowed(string owner, string layer, string targetOwner, string targetLayer)
    {
        if (layer is "Core" or "Contracts" or "Technical")
        {
            return false;
        }

        if (targetLayer == "Technical")
        {
            return layer is "Gateway" or "Host" or "Api" or "Infrastructure";
        }

        if (layer == "Gateway" || owner != targetOwner)
        {
            return targetLayer == "Contracts"
                && (layer is "Gateway" or "Host" or "Api" or "Infrastructure");
        }

        return layer switch
        {
            "Persistence" => targetLayer == "Core",
            "Infrastructure" => targetLayer is "Core" or "Contracts",
            "Host" or "Api" => targetLayer is "Core" or "Contracts" or "Infrastructure" or "Persistence",
            _ => false
        };
    }

    private static string ResolveProjectReference(string project, XElement reference)
    {
        var include = (string?)reference.Attribute("Include");

        Assert.False(string.IsNullOrWhiteSpace(include), $"ProjectReference must use an explicit path: {project}");
        Assert.DoesNotContain("$(", include!);
        Assert.DoesNotContain(";", include!);

        var directory = Path.GetDirectoryName(project)!;
        var relativePath = include!.Replace('\\', Path.DirectorySeparatorChar);

        return Path.GetFullPath(Path.Combine(directory, relativePath));
    }

    private static (string Owner, string Layer) DescribeProject(string project)
    {
        var relativePath = Path.GetRelativePath(RepositoryRoot, project);
        var parts = relativePath.Split(Path.DirectorySeparatorChar);

        if (parts.Length == 4
            && parts[0] == "src"
            && parts[1] == "Gateways"
            && parts[2] == "MelodiasMario.MobileGateway"
            && parts[3] == "MelodiasMario.MobileGateway.csproj")
        {
            return ("MobileGateway", "Gateway");
        }

        if (parts.Length == 4
            && parts[0] == "src"
            && parts[1] == "BuildingBlocks"
            && parts[2] == "MelodiasMario.InternalHttp"
            && parts[3] == "MelodiasMario.InternalHttp.csproj")
        {
            return ("InternalHttp", "Technical");
        }

        Assert.True(
            parts.Length == 5 && parts[0] == "src" && parts[1] == "Services",
            $"Unexpected project layout: {project}");

        var owner = parts[2];
        var projectName = parts[3];
        var prefix = $"MelodiasMario.{owner}.";

        Assert.Contains(owner, ServiceOwners);
        Assert.StartsWith(prefix, projectName);

        var layer = projectName[prefix.Length..];

        Assert.Contains(layer, GetServiceLayers(owner));
        Assert.Equal($"{projectName}.csproj", parts[4]);

        return (owner, layer);
    }

    private static string[] GetServiceLayers(string owner)
    {
        var hostLayer = owner == "Playback" ? "Host" : "Api";

        return new[] { "Core", "Contracts", "Persistence", "Infrastructure", hostLayer };
    }

    private static IEnumerable<string> GetProductionProjects()
    {
        var sourceDirectory = Path.Combine(RepositoryRoot, "src");

        return Directory.EnumerateFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFullPath);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MelodiasMario.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Run the architecture tests from a repository checkout.");
    }
}
