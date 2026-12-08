using System.Reflection;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace DC_bot_tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class PlaylistUseCaseConventionTests
{
    [Fact]
    public void EachUseCaseExposesOneCancellableAsyncOperation()
    {
        var types = typeof(GetPlaylistsUseCase).Assembly.GetExportedTypes()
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
