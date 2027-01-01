using MelodiasMario.InternalHttp.Constants;

namespace MelodiasMario.Playback.Host.Owner;

/// <summary>Applies common HTTP response policies to Playback routes.</summary>
internal static class PlaybackResponseFilters
{
    /// <summary>Prevents caching of private playback responses.</summary>
    internal static async ValueTask<object?> NoStoreAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = InternalHttpDefaults.NoStore;
        return await next(context);
    }
}
