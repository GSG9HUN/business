using System.Security.Claims;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.Playback.Contracts.Owner.V1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

/// <summary>Disposable signed owner endpoints used only by the isolated Discovery rehearsal.</summary>
internal static class GatewayOwners
{
    internal static async Task RunAsync(string owner)
    {
        var builder = WebApplication.CreateBuilder();
        if (!InternalAuthentication.Register(builder.Services, builder.Configuration, owner, "mobile-gateway"))
        {
            throw new InvalidOperationException("The rehearsal requires signed gateway requests.");
        }

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/health/live", () => Results.Ok());
        app.MapGet("/health/ready", () => Results.Ok());
        if (owner == "identity")
        {
            app.MapPost("/internal/v1/identity/guilds/access", Access)
                .RequireAuthorization(InternalAuthentication.Policy);
        }
        else
        {
            var views = app.MapGroup("/internal/v1/playback/views/read")
                .RequireAuthorization(InternalAuthentication.Policy);
            views.MapGet("/state/{guildId}", (ulong guildId) => new
            {
                guildId,
                data = new
                {
                    guildId,
                    currentTrackIdentifier = Identifier(guildId)
                }
            });
            views.MapPost("/tracks", Decode);
        }

        await app.RunAsync();
    }

    private static IResult Access(ClaimsPrincipal caller)
    {
        if (caller.FindFirst("actor_id")?.Value is not ("42" or "43")
            || !ulong.TryParse(caller.FindFirst("guild_id")?.Value, out var guildId)
            || !InternalAuthentication.HasDelegatedGuild(caller, guildId))
        {
            return Results.Unauthorized();
        }

        return Results.Ok(new
        {
            value = guildId is 123 or 124 or 125 ? 0 : 3
        });
    }

    private static string Identifier(ulong guildId) => guildId switch
    {
        123 => "encoded",
        124 => "track",
        125 => "slow",
        _ => throw new InvalidOperationException("Unexpected guild.")
    };

    private static IResult Decode(TrackSelection selection)
    {
        if (selection.Identifiers is not [var encoded] || encoded != Identifier(selection.GuildId))
        {
            return Results.BadRequest();
        }

        var track = new TrackMetadata("Mix", "Artist", "new", "youtube", "https://youtu.be/new", null,
            TimeSpan.FromMinutes(3), true, false);
        return Results.Ok(new
        {
            selection.GuildId,
            data = new[] { track }
        });
    }
}
