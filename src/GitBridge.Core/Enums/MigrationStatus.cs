namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the status of a migration operation.
/// </summary>
public enum MigrationStatus
{
    /// <summary>
    /// Migration is pending.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Migration is currently in progress.
    /// </summary>
    InProgress = 1,

    /// <summary>
    /// Migration completed successfully.
    /// </summary>
    Success = 2,

    /// <summary>
    /// Migration failed.
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Migration was cancelled.
    /// </summary>
    Cancelled = 4
}
