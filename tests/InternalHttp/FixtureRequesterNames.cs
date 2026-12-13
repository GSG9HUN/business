using MelodiasMario.Identity.Core.Users;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal sealed class FixtureRequesterNames : IRequesterNameReader
{
    public Task<IReadOnlyDictionary<ulong, string>> GetNamesAsync(ulong[] userIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<ulong, string>>(userIds.ToDictionary(id => id, _ => "Name"));
}
