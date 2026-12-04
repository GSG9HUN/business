using System.Xml.Linq;
using Xunit;

namespace MelodiasMario.ArchitectureTests;

public sealed class ProjectDependencyTests
{
    private static readonly string Root = FindRoot();
    private static readonly string[] Owners = { "Playback", "Playlists", "Discovery", "Identity" };

    [Fact]
    public void EveryServiceHasItsOwnProjects()
    {
        foreach (var owner in Owners)
        {
            foreach (var layer in new[] { "Core", "Contracts", "Persistence", "Infrastructure", owner == "Playback" ? "Host" : "Api" })
            {
                var name = $"MelodiasMario.{owner}.{layer}";
                var path = Path.Combine(Root, "src", "Services", owner, name, name + ".csproj");
                Assert.True(File.Exists(path), $"Missing service project: {path}");
            }
        }

        Assert.True(File.Exists(Path.Combine(Root, "src", "Gateways", "MelodiasMario.MobileGateway",
            "MelodiasMario.MobileGateway.csproj")));
    }

    [Fact]
    public void AllProductionProjectsAreInTheMigrationSolution()
    {
        var solution = File.ReadAllText(Path.Combine(Root, "MelodiasMario.sln")).Replace('\\', '/');
        foreach (var project in ProductionProjects())
        {
            var relativePath = Path.GetRelativePath(Root, project).Replace('\\', '/');
            Assert.True(solution.Contains("\"" + relativePath + "\"", StringComparison.Ordinal),
                $"Project missing from MelodiasMario.sln: {relativePath}");
        }
    }

    [Fact]
    public void CoreAndContractsDoNotReferenceTechnologyOrOtherProjects()
    {
        foreach (var project in ProductionProjects())
        {
            var (_, layer) = Describe(project);
            if (layer is not ("Core" or "Contracts"))
                continue;

            var xml = XDocument.Load(project);
            Assert.Equal("Microsoft.NET.Sdk", (string?)xml.Root?.Attribute("Sdk"));
            foreach (var item in xml.Descendants().Where(x => x.Name.LocalName is
                         "ProjectReference" or "PackageReference" or "FrameworkReference" or "Reference" or "Import"))
                Assert.Fail($"Unexpected dependency in isolated {layer} project {project}: {item}");
        }
    }

    [Fact]
    public void ReferencesRespectServiceOwnership()
    {
        var known = ProductionProjects().ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var project in known)
        {
            var (owner, layer) = Describe(project);
            foreach (var reference in XDocument.Load(project).Descendants().Where(x => x.Name.LocalName == "ProjectReference"))
            {
                var include = (string?)reference.Attribute("Include");
                Assert.False(string.IsNullOrWhiteSpace(include), $"ProjectReference must use an explicit path: {project}");
                Assert.DoesNotContain("$(", include!);
                Assert.DoesNotContain(";", include!);
                var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!,
                    include!.Replace('\\', Path.DirectorySeparatorChar)));
                Assert.True(known.Contains(target), $"Reference outside new service graph: {project} -> {target}");
                var (targetOwner, targetLayer) = Describe(target);
                Assert.True(IsAllowed(owner, layer, targetOwner, targetLayer),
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
    public void DependencyPolicyExamples(string owner, string layer, string targetOwner, string targetLayer, bool expected)
        => Assert.Equal(expected, IsAllowed(owner, layer, targetOwner, targetLayer));

    private static bool IsAllowed(string owner, string layer, string targetOwner, string targetLayer)
    {
        if (layer is "Core" or "Contracts" or "Technical")
            return false;
        if (targetLayer == "Technical")
            return layer is "Gateway" or "Host" or "Api" or "Infrastructure";
        if (layer == "Gateway" || owner != targetOwner)
            return targetLayer == "Contracts" && layer is "Gateway" or "Host" or "Api" or "Infrastructure";

        return layer switch
        {
            "Persistence" => targetLayer == "Core",
            "Infrastructure" => targetLayer is "Core" or "Contracts",
            "Host" or "Api" => targetLayer is "Core" or "Contracts" or "Infrastructure" or "Persistence",
            _ => false
        };
    }

    private static (string Owner, string Layer) Describe(string project)
    {
        var parts = Path.GetRelativePath(Root, project).Split(Path.DirectorySeparatorChar);
        if (parts.Length == 4 && parts[0] == "src" && parts[1] == "Gateways"
            && parts[2] == "MelodiasMario.MobileGateway"
            && parts[3] == "MelodiasMario.MobileGateway.csproj")
            return ("MobileGateway", "Gateway");

        if (parts.Length == 4 && parts[0] == "src" && parts[1] == "BuildingBlocks"
            && parts[2] == "MelodiasMario.InternalHttp"
            && parts[3] == "MelodiasMario.InternalHttp.csproj")
            return ("InternalHttp", "Technical");

        Assert.True(parts.Length == 5 && parts[0] == "src" && parts[1] == "Services",
            $"Unexpected project layout: {project}");
        var owner = parts[2];
        Assert.Contains(owner, Owners);
        var prefix = $"MelodiasMario.{owner}.";
        Assert.StartsWith(prefix, parts[3]);
        var layer = parts[3][prefix.Length..];
        Assert.Contains(layer, new[] { "Core", "Contracts", "Infrastructure", "Persistence", owner == "Playback" ? "Host" : "Api" });
        Assert.Equal(parts[3] + ".csproj", parts[4]);
        return (owner, layer);
    }

    private static IEnumerable<string> ProductionProjects()
        => Directory.EnumerateFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFullPath);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MelodiasMario.sln")))
                return dir.FullName;
        throw new InvalidOperationException("Run the architecture tests from a repository checkout.");
    }
}
