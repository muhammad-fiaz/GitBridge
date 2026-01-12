using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents the result of a migration operation.
/// </summary>
public sealed class MigrationResult
{
    /// <summary>
    /// Gets or sets the unique identifier for this migration.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the migration status.
    /// </summary>
    public MigrationStatus Status { get; set; }

    /// <summary>
    /// Gets or sets the source provider type.
    /// </summary>
    public ProviderType SourceProviderType { get; set; }

    /// <summary>
    /// Gets or sets the destination provider type.
    /// </summary>
    public ProviderType DestinationProviderType { get; set; }

    /// <summary>
    /// Gets or sets the source repository full name.
    /// </summary>
    public string SourceRepository { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the destination repository full name.
    /// </summary>
    public string DestinationRepository { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the operation mode used.
    /// </summary>
    public GitOperationMode OperationMode { get; set; }

    /// <summary>
    /// Gets or sets when the migration started.
    /// </summary>
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when the migration completed.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// Gets the duration of the migration.
    /// </summary>
    public TimeSpan? Duration => CompletedAt.HasValue
        ? CompletedAt.Value - StartedAt
        : null;

    /// <summary>
    /// Gets or sets the repository size in bytes.
    /// </summary>
    public long? RepositorySizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the error message (if failed).
    /// Note: This should NOT contain any secrets.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the error code (if failed).
    /// </summary>
    public string? ErrorCode { get; set; }

    /// <summary>
    /// Gets or sets standard output from Git operations.
    /// Note: This should NOT contain any secrets.
    /// </summary>
    public string? GitOutput { get; set; }

    /// <summary>
    /// Gets a value indicating whether the migration was successful.
    /// </summary>
    public bool IsSuccess => Status == MigrationStatus.Success;

    /// <summary>
    /// Creates a successful migration result.
    /// </summary>
    public static MigrationResult Success(MigrationConfig config, long? sizeBytes = null, string? gitOutput = null) => new()
    {
        Status = MigrationStatus.Success,
        SourceProviderType = config.SourceProvider.ProviderType,
        DestinationProviderType = config.DestinationProvider.ProviderType,
        SourceRepository = config.SourceRepository.FullName,
        DestinationRepository = config.DestinationRepository.FullName,
        OperationMode = config.OperationMode,
        CompletedAt = DateTimeOffset.UtcNow,
        RepositorySizeBytes = sizeBytes,
        GitOutput = gitOutput
    };

    /// <summary>
    /// Creates a failed migration result.
    /// </summary>
    public static MigrationResult Failure(MigrationConfig config, string errorMessage, string? errorCode = null, string? gitOutput = null) => new()
    {
        Status = MigrationStatus.Failed,
        SourceProviderType = config.SourceProvider.ProviderType,
        DestinationProviderType = config.DestinationProvider.ProviderType,
        SourceRepository = config.SourceRepository.FullName,
        DestinationRepository = config.DestinationRepository.FullName,
        OperationMode = config.OperationMode,
        CompletedAt = DateTimeOffset.UtcNow,
        ErrorMessage = errorMessage,
        ErrorCode = errorCode,
        GitOutput = gitOutput
    };

    /// <summary>
    /// Creates a cancelled migration result.
    /// </summary>
    public static MigrationResult Cancelled(MigrationConfig config) => new()
    {
        Status = MigrationStatus.Cancelled,
        SourceProviderType = config.SourceProvider.ProviderType,
        DestinationProviderType = config.DestinationProvider.ProviderType,
        SourceRepository = config.SourceRepository.FullName,
        DestinationRepository = config.DestinationRepository.FullName,
        OperationMode = config.OperationMode,
        CompletedAt = DateTimeOffset.UtcNow
    };
}
