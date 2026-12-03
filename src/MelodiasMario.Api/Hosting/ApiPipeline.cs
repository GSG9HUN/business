namespace API.Hosting;

/// <summary>Preserves the API middleware order.</summary>
internal static class ApiPipeline
{
    /// <summary>Applies development OpenAPI and the existing middleware sequence.</summary>
    internal static void Configure(WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
    }
}
