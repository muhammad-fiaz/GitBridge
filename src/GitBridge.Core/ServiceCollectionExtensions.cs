using GitBridge.Core.Abstractions;
using GitBridge.Core.Data;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Services;
using GitBridge.Core.Services.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GitBridge.Core;

/// <summary>
/// Service collection extensions for GitBridge Core services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds GitBridge Core services to the service collection.
    /// </summary>
    public static IServiceCollection AddGitBridgeCore(this IServiceCollection services, string? databasePath = null)
    {
        // App path service (singleton - manages all application directories)
        services.AddSingleton<IAppPathService, AppPathService>();

        // Database
        var dbPath = databasePath ?? GetDefaultDatabasePath();
        services.AddDbContext<GitBridgeDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        // Repositories
        services.AddScoped<IProviderConfigRepository, ProviderConfigRepository>();
        services.AddScoped<IAuthConfigRepository, AuthConfigRepository>();
        services.AddScoped<IMigrationHistoryRepository, MigrationHistoryRepository>();
        services.AddScoped<IAppSettingsRepository, AppSettingsRepository>();
        services.AddScoped<IOperationHistoryRepository, OperationHistoryRepository>();
        services.AddScoped<IDestinationProfileRepository, DestinationProfileRepository>(); // Deprecated stub

        // Secure token storage
        services.AddDataProtection();
        services.AddScoped<ISecureTokenStorage, SecureTokenStorage>();

        // HTTP client factory
        services.AddHttpClient();

        // Git providers (transient - created per request)
        services.AddTransient<GitHubProvider>();
        services.AddTransient<GitLabProvider>();
        services.AddTransient<BitbucketProvider>();
        services.AddTransient<CodebergProvider>();
        services.AddTransient<LocalProvider>();
        services.AddTransient<CustomProvider>();

        // Provider factory
        services.AddSingleton<IGitProviderFactory, GitProviderFactory>();

        // Git engine
        services.AddSingleton<IGitEngine, GitEngine>();

        // Migrator
        services.AddScoped<IRepoMigrator, RepoMigrator>();

        // Update checker
        services.AddScoped<IUpdateChecker, UpdateChecker>();

        // Logging service
        services.AddSingleton<ILoggingService, LoggingService>();

        // System info service
        services.AddSingleton<ISystemInfoService, SystemInfoService>();

        // Auto-start service
        services.AddSingleton<IAutoStartService, AutoStartService>();

        // Project validation service
        services.AddScoped<IProjectValidationService, ProjectValidationService>();

        return services;
    }

    /// <summary>
    /// Ensures the database is created and migrations are applied.
    /// </summary>
    public static async Task EnsureDatabaseCreatedAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<GitBridgeDbContext>();
        await context.Database.EnsureCreatedAsync();
    }

    private static string GetDefaultDatabasePath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var gitBridgePath = Path.Combine(appDataPath, "GitBridge");

        if (!Directory.Exists(gitBridgePath))
        {
            Directory.CreateDirectory(gitBridgePath);
        }

        return Path.Combine(gitBridgePath, "gitbridge.db");
    }
}
