using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace MelodiasMario.ArchitectureTests;

public sealed partial class ProjectDependencyTests
{
    private const string PlaybackRoot = "src/Services/Playback/MelodiasMario.Playback.";
    private const string GatewayTargets = "src/Gateways/MelodiasMario.MobileGateway/Realtime/Publishing/RealtimeCallbackNames.cs";
    private const string MobileModel = "MobileApp/core/model/src/commonMain/kotlin/com/dc/melodiasmario/core/model/realtime/";
    private const string MobileNetwork = "MobileApp/core/network/src/";
    private const string MobileShared = "MobileApp/shared/src/commonMain/";

    [Fact]
    public void MobileRealtimeNamesMatchThePublishedContract()
    {
        var outbox = Directory.GetFiles(Path.Combine(RepositoryRoot, PlaybackRoot + "Core/Realtime"), "*EventNames.cs")
            .SelectMany(ReadConstants).ToArray();
        Assert.NotEmpty(outbox);
        Assert.Distinct(outbox);
        foreach (var name in ReadConstants(PlaybackRoot + "Contracts/Realtime/PlaybackDeltaSources.cs"))
        {
            Assert.Contains(name, outbox);
        }

        var targets = ReadConstants(GatewayTargets);
        var accountAndPlaylist = targets.Where(name => name.StartsWith("Playlist", StringComparison.Ordinal)
            || name is "FavoritesChanged" or "GuildListChanged" or "GuildMembershipChanged" or "GuildAccessChanged");
        var events = ReadMobileEvents();
        Assert.Equal(outbox.Concat(accountAndPlaylist).Order(), events.Values.Order());

        var direct = ReadConstants(PlaybackRoot + "Core/Realtime/BotControlEventNames.cs")
            .Concat(ReadConstants(PlaybackRoot + "Core/Realtime/AudioEffectsEventNames.cs"));
        var callbacks = Regex.Matches(ReadSource(MobileModel + "RealtimeCallbackNames.kt"),
            @"const val (\w+): String = (?:RealtimeEventNames\.(\w+)|""(\w+)"")")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Success
                ? events[match.Groups[2].Value] : match.Groups[3].Value);
        Assert.Equal(targets.Concat(direct).Order(), callbacks.Values.Order());

        foreach (var file in new[]
        {
            "androidMain/kotlin/com/dc/melodiasmario/core/network/realtime/MobileRealtimeClient.android.kt",
            "commonMain/kotlin/com/dc/melodiasmario/core/network/realtime/MobileRealtimeEventDecoder.kt"
        })
        {
            var registered = Regex.Matches(ReadSource(MobileNetwork + file), @"RealtimeCallbackNames\.(\w+)")
                .Select(match => match.Groups[1].Value).Distinct();
            Assert.Equal(callbacks.Keys.Order(), registered.Order());
        }
    }

    [Fact]
    public void EveryUserFacingEventHasALocalizedNotice()
    {
        var commands = ReadConstants(PlaybackRoot + "Core/Realtime/BotControlEventNames.cs");
        var expected = ReadMobileEvents().Where(pair => !commands.Contains(pair.Value)).Select(pair => pair.Key);
        var source = ReadSource(MobileShared + "kotlin/com/dc/melodiasmario/shared/presentation/navigation/RealtimeNotices.kt");
        var notices = Regex.Matches(source, @"RealtimeEventNames\.(\w+) to Res\.string\.(\w+)")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
        Assert.Equal(expected.Order(), notices.Keys.Order());
        foreach (var locale in new[] { "values", "values-en" })
        {
            var resources = XDocument.Parse(ReadSource(MobileShared + $"composeResources/{locale}/realtime.xml"))
                .Descendants("string").ToDictionary(element => element.Attribute("name")!.Value, element => element.Value);
            Assert.Equal(notices.Values.Order(), resources.Keys.Order());
            Assert.All(resources.Values, message => Assert.False(string.IsNullOrWhiteSpace(message)));
        }
    }

    private static Dictionary<string, string> ReadMobileEvents() =>
        Regex.Matches(ReadSource(MobileModel + "RealtimeEventNames.kt"), @"const val (\w+): String = ""(\w+)""")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

    private static string[] ReadConstants(string path) =>
        Regex.Matches(ReadSource(path), @"const string \w+ = ""(\w+)"";")
            .Select(match => match.Groups[1].Value).ToArray();

    private static string ReadSource(string path) => File.ReadAllText(Path.Combine(RepositoryRoot, path));
}
