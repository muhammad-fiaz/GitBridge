using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Main repository migration service that orchestrates the migration process.
/// </summary>
public sealed class RepoMigrator : IRepoMigrator
{
    private readonly IGitProviderFactory _providerFactory;
    private readonly IGitEngine _gitEngine;
    private readonly IMigrationHistoryRepository _migrationHistoryRepository;
    private readonly ILogger<RepoMigrator> _logger;

    public RepoMigrator(
        IGitProviderFactory providerFactory,
        IGitEngine gitEngine,
        IMigrationHistoryRepository migrationHistoryRepository,
        ILogger<RepoMigrator> logger)
    {
        _providerFactory = providerFactory;
        _gitEngine = gitEngine;
        _migrationHistoryRepository = migrationHistoryRepository;
        _logger = logger;
    }

    public async Task<MigrationResult> MigrateAsync(
        MigrationConfig config,
        IProgress<MigrationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var migrationId = Guid.NewGuid();
        var startTime = DateTimeOffset.UtcNow;

        _logger.LogInformation("Starting migration {MigrationId}: {Source} -> {Destination}",
            migrationId,
            config.SourceRepository.FullName,
            config.DestinationRepository.FullName);

        progress?.Report(MigrationProgress.Validating("Initializing migration..."));

        string? tempPath = null;

        try
        {
            // Create providers
            var sourceProvider = _providerFactory.CreateProvider(config.SourceProvider);
            var destProvider = _providerFactory.CreateProvider(config.DestinationProvider);

            // Validate source authentication
            progress?.Report(MigrationProgress.Validating("Validating source authentication..."));
            var sourceToken = config.SourceToken;

            if (sourceProvider.ProviderType != ProviderType.Local)
            {
                if (!await sourceProvider.ValidateAuthenticationAsync(sourceToken, cancellationToken))
                {
                    _logger.LogWarning("Source authentication validation failed");
                    return CreateFailedResult(migrationId, config, startTime, "Source authentication failed");
                }
            }

            // Validate destination authentication
            progress?.Report(MigrationProgress.Validating("Validating destination authentication..."));
            var destToken = config.DestinationToken;

            if (destProvider.ProviderType != ProviderType.Local)
            {
                if (!await destProvider.ValidateAuthenticationAsync(destToken, cancellationToken))
                {
                    _logger.LogWarning("Destination authentication validation failed");
                    return CreateFailedResult(migrationId, config, startTime, "Destination authentication failed");
                }
            }

            // Check if destination repository needs to be created
            var destRepo = config.DestinationRepository;
            if (config.CreateDestinationIfNotExists && destProvider.ProviderType != ProviderType.Local)
            {
                progress?.Report(MigrationProgress.Validating("Checking destination repository..."));

                var exists = await destProvider.RepositoryExistsAsync(
                    destRepo.Owner ?? string.Empty,
                    destRepo.Name,
                    destToken,
                    cancellationToken);

                if (!exists)
                {
                    _logger.LogInformation("Creating destination repository: {Name}", destRepo.Name);
                    destRepo = await destProvider.CreateRepositoryAsync(
                        destRepo.Owner ?? string.Empty,
                        destRepo.Name,
                        config.SourceRepository.Description,
                        config.SourceRepository.IsPrivate,
                        destToken,
                        cancellationToken);
                }
            }

            // Create temporary directory for clone
            tempPath = config.TempDirectory ?? Path.Combine(Path.GetTempPath(), "GitBridge", migrationId.ToString());
            Directory.CreateDirectory(tempPath);

            // Get authenticated clone URLs
            var sourceCloneUrl = sourceProvider.GetAuthenticatedCloneUrl(config.SourceRepository, sourceToken);
            var destCloneUrl = destProvider.GetAuthenticatedCloneUrl(destRepo, destToken);

            // Clone source repository
            progress?.Report(MigrationProgress.Cloning(0, "Cloning source repository..."));

            var cloneProgress = new Progress<GitProgress>(gp =>
            {
                progress?.Report(MigrationProgress.Cloning(gp.ProgressPercent, gp.Message));
            });

            var cloneResult = await _gitEngine.CloneAsync(
                sourceCloneUrl,
                tempPath,
                config.OperationMode,
                cloneProgress,
                cancellationToken);

            if (!cloneResult.Success)
            {
                _logger.LogError("Clone failed: {Error}", cloneResult.StandardError);
                return CreateFailedResult(migrationId, config, startTime, $"Clone failed: {cloneResult.StandardError}");
            }

            // Push to destination
            progress?.Report(MigrationProgress.Pushing(0, "Pushing to destination repository..."));

            var pushProgress = new Progress<GitProgress>(gp =>
            {
                progress?.Report(MigrationProgress.Pushing(gp.ProgressPercent, gp.Message));
            });

            var pushResult = await _gitEngine.PushAsync(
                tempPath,
                destCloneUrl,
                config.OperationMode,
                pushProgress,
                cancellationToken);

            if (!pushResult.Success)
            {
                _logger.LogError("Push failed: {Error}", pushResult.StandardError);
                return CreateFailedResult(migrationId, config, startTime, $"Push failed: {pushResult.StandardError}");
            }

            // Finalize
            progress?.Report(MigrationProgress.Finalizing("Finalizing migration..."));

            // Create success result using factory method
            var result = MigrationResult.Success(config, cloneResult.RepositorySizeBytes, cloneResult.StandardOutput);
            result.Id = migrationId;
            result.StartedAt = startTime;

            // Persist migration result
            await _migrationHistoryRepository.CreateAsync(result, cancellationToken);

            progress?.Report(MigrationProgress.Completed("Migration completed successfully!"));
            _logger.LogInformation("Migration {MigrationId} completed successfully in {Duration}", migrationId, result.Duration);

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Migration {MigrationId} was cancelled", migrationId);
            var cancelledResult = MigrationResult.Cancelled(config);
            cancelledResult.Id = migrationId;
            cancelledResult.StartedAt = startTime;
            return cancelledResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Migration {MigrationId} failed with exception", migrationId);
            return CreateFailedResult(migrationId, config, startTime, ex.Message);
        }
        finally
        {
            // Cleanup
            if (!config.PreserveTempClone && tempPath is not null && Directory.Exists(tempPath))
            {
                try
                {
                    Directory.Delete(tempPath, recursive: true);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to cleanup temporary directory: {Path}", tempPath);
                }
            }
        }
    }

    public async Task<IReadOnlyList<string>> ValidateConfigurationAsync(
        MigrationConfig config,
        CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        try
        {
            // Validate source
            if (config.SourceProvider is null)
            {
                errors.Add("Source provider configuration is required");
            }

            if (config.DestinationProvider is null)
            {
                errors.Add("Destination provider configuration is required");
            }

            if (config.SourceRepository is null)
            {
                errors.Add("Source repository information is required");
            }

            if (config.DestinationRepository is null)
            {
                errors.Add("Destination repository information is required");
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            // Validate Git availability
            if (!await _gitEngine.IsGitAvailableAsync())
            {
                errors.Add("Git is not available on this system");
                return errors;
            }

            // Validate source provider authentication
            if (config.SourceProvider!.ProviderType != ProviderType.Local)
            {
                var sourceProvider = _providerFactory.CreateProvider(config.SourceProvider);
                if (!await sourceProvider.ValidateAuthenticationAsync(config.SourceToken, cancellationToken))
                {
                    errors.Add("Source provider authentication is invalid");
                }
            }

            // Validate destination provider authentication
            if (config.DestinationProvider!.ProviderType != ProviderType.Local)
            {
                var destProvider = _providerFactory.CreateProvider(config.DestinationProvider);
                if (!await destProvider.ValidateAuthenticationAsync(config.DestinationToken, cancellationToken))
                {
                    errors.Add("Destination provider authentication is invalid");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Configuration validation failed with exception");
            errors.Add($"Validation error: {ex.Message}");
        }

        return errors;
    }

    public Task<TimeSpan?> EstimateDurationAsync(
        MigrationConfig config,
        CancellationToken cancellationToken = default)
    {
        // Estimate based on repository size
        // Assume ~1MB/s transfer rate for estimation
        var sizeBytes = config.SourceRepository?.SizeBytes ?? 0;
        if (sizeBytes <= 0)
        {
            return Task.FromResult<TimeSpan?>(null);
        }

        // Convert to KB and Clone + Push = 2x transfer
        var estimatedSeconds = (sizeBytes / 1024.0 / 1024.0) * 2;

        // Add overhead for git operations
        estimatedSeconds += 30;

        return Task.FromResult<TimeSpan?>(TimeSpan.FromSeconds(estimatedSeconds));
    }

    private MigrationResult CreateFailedResult(
        Guid migrationId,
        MigrationConfig config,
        DateTimeOffset startTime,
        string errorMessage,
        MigrationStatus status = MigrationStatus.Failed)
    {
        var result = MigrationResult.Failure(config, errorMessage);
        result.Id = migrationId;
        result.StartedAt = startTime;
        result.Status = status;

        // Persist failed result async (fire and forget)
        _ = _migrationHistoryRepository.CreateAsync(result);

        return result;
    }
}
