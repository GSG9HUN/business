namespace API.Hosting.Configuration;

/// <summary>Builds the unchanged PostgreSQL connection string from required environment settings.</summary>
internal static class PostgresConnectionSettings
{
    /// <summary>Reads the required database settings in the existing order.</summary>
    internal static string BuildConnectionString()
    {
        var postgresHost = ApiEnvironmentConfiguration.GetRequiredEnvironmentVariable(
            ApiStartupConstants.PostgresHostEnvironmentVariable
        );
        var postgresPort = ApiEnvironmentConfiguration.GetRequiredEnvironmentVariable(
            ApiStartupConstants.PostgresPortEnvironmentVariable
        );
        var postgresDb = ApiEnvironmentConfiguration.GetRequiredEnvironmentVariable(ApiStartupConstants.PostgresDbEnvironmentVariable);
        var postgresUser = ApiEnvironmentConfiguration.GetRequiredEnvironmentVariable(
            ApiStartupConstants.PostgresUserEnvironmentVariable
        );
        var postgresPassword = ApiEnvironmentConfiguration.GetRequiredEnvironmentVariable(
            ApiStartupConstants.PostgresPasswordEnvironmentVariable
        );

        return
            $"Host={postgresHost};Port={postgresPort};Database={postgresDb};Username={postgresUser};Password={postgresPassword}";
    }
}
