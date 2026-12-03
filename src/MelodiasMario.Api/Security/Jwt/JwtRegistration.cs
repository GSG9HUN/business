using System.Text;
using API.Hosting.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace API.Security.Jwt;

/// <summary>Preserves bearer validation and SignalR query-token handling.</summary>
internal static class JwtRegistration
{
    /// <summary>Registers the existing JWT handler, lifetime checks and hub token extraction.</summary>
    internal static void AddApiJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtKey = configuration[ApiStartupConstants.SigningKey]
                     ?? throw new InvalidOperationException("Missing AppAuth:SigningKey.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = configuration[ApiStartupConstants.Issuer],
                    ValidateAudience = true,
                    ValidAudience = configuration[ApiStartupConstants.Audience],
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(ApiStartupConstants.JwtClockSkewSeconds)
                };

                options.Events = new JwtBearerEvents()
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query[ApiStartupConstants.AccessTokenQueryParameter];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken)
                            && path.StartsWithSegments(ApiStartupConstants.MobileUpdatesHubPath))
                        {
                            context.Token = accessToken;
                        }

                        return Task.CompletedTask;
                    }
                };
            });
    }
}
