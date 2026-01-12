using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents a record in the operation history.
/// </summary>
public sealed class OperationHistory
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the migration result ID.
    /// </summary>
    public Guid? MigrationResultId { get; set; }

    /// <summary>
    /// Gets or sets the operation type (Clone, Push, Mirror, etc.).
    /// </summary>
    public GitOperationMode OperationType { get; set; }

    /// <summary>
    /// Gets or sets the repository name.
    /// </summary>
    public string RepositoryName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source URL (sanitized, no credentials).
    /// </summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the destination URL (sanitized, no credentials).
    /// </summary>
    public string? DestinationUrl { get; set; }

    /// <summary>
    /// Gets or sets when the operation started.
    /// </summary>
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when the operation completed.
    /// </summary>
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// Gets the duration of the operation.
    /// </summary>
    public TimeSpan? Duration => CompletedAt.HasValue
        ? CompletedAt.Value - StartedAt
        : null;

    /// <summary>
    /// Gets or sets whether the operation was successful.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Gets or sets the repository size in bytes.
    /// </summary>
    public long? SizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the error summary (no secrets).
    /// </summary>
    public string? ErrorSummary { get; set; }

    /// <summary>
    /// Gets or sets the number of objects transferred.
    /// </summary>
    public int? ObjectsTransferred { get; set; }

    /// <summary>
    /// Gets or sets the number of branches transferred.
    /// </summary>
    public int? BranchesTransferred { get; set; }
}
