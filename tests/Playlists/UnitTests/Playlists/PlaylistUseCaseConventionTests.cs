using System.Reflection;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace MelodiasMario.Playlists.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class PlaylistUseCaseConventionTests
{
    [Theory]
    [InlineData(typeof(GetPlaylistsUseCase))]
    [InlineData(typeof(LoadPlaylistUseCase))]
    public void EachUseCaseExposesOneCancellableAsyncOperation(Type example)
    {
        var types = example.Assembly.GetExportedTypes()
            .Where(type => type.Name.EndsWith("UseCase", StringComparison.Ordinal));

        Assert.NotEmpty(types);

        foreach (var type in types)
        {
            var method = Assert.Single(type.GetMethods(BindingFlags.Public | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.DeclaredOnly));
            Assert.Equal("ExecuteAsync", method.Name);
            Assert.True(typeof(Task).IsAssignableFrom(method.ReturnType), type.Name);
            Assert.Equal(typeof(CancellationToken), method.GetParameters().Last().ParameterType);
        }
    }
}
