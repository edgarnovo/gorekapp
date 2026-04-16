using Azure.Data.Tables;
using Azure.Identity;
using Microsoft.Extensions.Azure;
using GoRekapp.Configurations;
using GoRekapp.Models.Constants;
using GoRekapp.Repositories;
using GoRekapp.Repositories.Interfaces;
using GoRekapp.Services;
using GoRekapp.Services.Interfaces;

namespace GoRekapp;

public static class DependencyInjectionExtensions
{
    public static void AddStravaConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var stravaConfiguration = configuration.GetSection("Strava").Get<StravaConfiguration>()
            ?? new StravaConfiguration();

        services.AddSingleton(stravaConfiguration);

        services.AddHttpClient(AppConstants.Clients.StravaClient, httpClient =>
        {
            httpClient.BaseAddress = new Uri(stravaConfiguration.BaseApiUrl!);
        });

        services.AddHttpClient(AppConstants.Clients.StravaOAuthClient, httpClient =>
        {
            httpClient.BaseAddress = new Uri(stravaConfiguration.BaseOAuthUrl!);
        });

        services.AddScoped<IStravaService, StravaService>();
        services.AddScoped<IOAuthService, OAuthService>();
    }

    public static void AddOpenMeteoConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var openMeteoConfiguration = configuration.GetSection("OpenMeteo").Get<OpenMeteoConfiguration>()
            ?? new OpenMeteoConfiguration();

        services.AddSingleton(openMeteoConfiguration);

        services.AddHttpClient(AppConstants.Clients.OpenMeteoClient, httpClient =>
        {
            httpClient.BaseAddress = new Uri(openMeteoConfiguration.BaseUrl!);
        });
    }

    public static void AddTablesConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var activitiesTableName = configuration["TableStorage:Activities:TableName"]
                              ?? throw new InvalidOperationException("TableStorage:Activities:TableName must be defined.");

        var tokensTableName = configuration["TableStorage:Tokens:TableName"]
                              ?? throw new InvalidOperationException("TableStorage:Tokens:TableName must be defined.");

        services.AddScoped<IActivityTableStorageRepository>(serviceProvider =>
            new ActivityTableStorageRepository(
                serviceProvider.GetRequiredService<IAzureClientFactory<TableServiceClient>>(),
                serviceProvider.GetRequiredService<ILogger<ActivityTableStorageRepository>>(),
                activitiesTableName)
        );

        services.AddScoped<ITokenTableStorageRepository>(serviceProvider =>
            new TokenTableStorageRepository(
                serviceProvider.GetRequiredService<IAzureClientFactory<TableServiceClient>>(),
                serviceProvider.GetRequiredService<ILogger<TokenTableStorageRepository>>(),
                tokensTableName)
        );

        var tableStorageUri = configuration["TableStorage:Uri"]
                              ?? throw new InvalidOperationException("TableStorage:Uri must be defined.");

        services.AddAzureClients(builder =>
        {
            var credential = new ManagedIdentityCredential();

            builder.AddTableServiceClient(new Uri(tableStorageUri))
                .WithCredential(credential)
                .WithName(AppConstants.Clients.TableStorageClient);
        });
    }
}
