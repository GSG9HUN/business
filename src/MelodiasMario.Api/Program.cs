using API.Hosting;
using API.Hosting.Configuration;
using API.Hosting.DependencyInjection;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

ApiEnvironmentConfiguration.Configure(builder.Configuration);

var postgresConnectionString = PostgresConnectionSettings.BuildConnectionString();

builder.Services.AddApiServices(builder.Configuration, postgresConnectionString);

var app = builder.Build();

ApiPipeline.Configure(app);
ApiEndpointRegistration.MapApiEndpoints(app);

app.Run();
