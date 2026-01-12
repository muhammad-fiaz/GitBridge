using GitBridge.Core.Data.Entities;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository for managing application settings.
/// </summary>
public interface IAppSettingsRepository
{
    Task<AppSettings> GetAsync(CancellationToken cancellationToken = default);
    Task<AppSettings> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of application settings repository.
/// </summary>
public sealed class AppSettingsRepository : IAppSettingsRepository
{
    private readonly GitBridgeDbContext _context;
    private readonly ILogger<AppSettingsRepository> _logger;

    public AppSettingsRepository(GitBridgeDbContext context, ILogger<AppSettingsRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        var entity = await _context.AppSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            // Create default settings
            var defaultSettings = new AppSettings();
            return await SaveAsync(defaultSettings, cancellationToken);
        }

        return MapToModel(entity);
    }

    public async Task<AppSettings> SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        var existingEntity = await _context.AppSettings.FirstOrDefaultAsync(cancellationToken);

        if (existingEntity is null)
        {
            var newEntity = MapToEntity(settings);
            newEntity.ModifiedAt = DateTimeOffset.UtcNow;
            _context.AppSettings.Add(newEntity);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Created application settings");
            return MapToModel(newEntity);
        }

        existingEntity.Theme = settings.Theme;
        existingEntity.DefaultSourceProviderId = settings.DefaultSourceProviderId;
        existingEntity.DefaultDestinationProviderId = settings.DefaultDestinationProviderId;
        existingEntity.DefaultTempDirectory = settings.DefaultTempDirectory;
        existingEntity.WindowWidth = settings.WindowWidth;
        existingEntity.WindowHeight = settings.WindowHeight;
        existingEntity.WindowX = settings.WindowX;
        existingEntity.WindowY = settings.WindowY;
        existingEntity.IsMaximized = settings.IsMaximized;
        existingEntity.ShowDetailedGitOutput = settings.ShowDetailedGitOutput;
        existingEntity.ConfirmBeforeMigration = settings.ConfirmBeforeMigration;
        existingEntity.AutoCleanupTempDirectories = settings.AutoCleanupTempDirectories;
        existingEntity.MaxConcurrentMigrations = settings.MaxConcurrentMigrations;
        existingEntity.MaxHistoryEntries = settings.MaxHistoryEntries;
        existingEntity.ModifiedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogDebug("Updated application settings");
        return MapToModel(existingEntity);
    }

    private static AppSettings MapToModel(AppSettingsEntity entity) => new()
    {
        Id = entity.Id,
        Theme = entity.Theme,
        DefaultSourceProviderId = entity.DefaultSourceProviderId,
        DefaultDestinationProviderId = entity.DefaultDestinationProviderId,
        DefaultTempDirectory = entity.DefaultTempDirectory,
        WindowWidth = entity.WindowWidth,
        WindowHeight = entity.WindowHeight,
        WindowX = entity.WindowX,
        WindowY = entity.WindowY,
        IsMaximized = entity.IsMaximized,
        ShowDetailedGitOutput = entity.ShowDetailedGitOutput,
        ConfirmBeforeMigration = entity.ConfirmBeforeMigration,
        AutoCleanupTempDirectories = entity.AutoCleanupTempDirectories,
        MaxConcurrentMigrations = entity.MaxConcurrentMigrations,
        MaxHistoryEntries = entity.MaxHistoryEntries,
        ModifiedAt = entity.ModifiedAt
    };

    private static AppSettingsEntity MapToEntity(AppSettings model) => new()
    {
        Id = model.Id,
        Theme = model.Theme,
        DefaultSourceProviderId = model.DefaultSourceProviderId,
        DefaultDestinationProviderId = model.DefaultDestinationProviderId,
        DefaultTempDirectory = model.DefaultTempDirectory,
        WindowWidth = model.WindowWidth,
        WindowHeight = model.WindowHeight,
        WindowX = model.WindowX,
        WindowY = model.WindowY,
        IsMaximized = model.IsMaximized,
        ShowDetailedGitOutput = model.ShowDetailedGitOutput,
        ConfirmBeforeMigration = model.ConfirmBeforeMigration,
        AutoCleanupTempDirectories = model.AutoCleanupTempDirectories,
        MaxConcurrentMigrations = model.MaxConcurrentMigrations,
        MaxHistoryEntries = model.MaxHistoryEntries,
        ModifiedAt = model.ModifiedAt
    };
}
