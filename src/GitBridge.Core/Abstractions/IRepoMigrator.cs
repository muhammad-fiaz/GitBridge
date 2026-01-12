using GitBridge.Core.Models;

namespace GitBridge.Core.Abstractions;

/// <summary>
/// Represents progress information for migration operations.
/// </summary>
public sealed class MigrationProgress
{
    /// <summary>
    /// Gets or sets the current phase of the migration.
    /// </summary>
    public string Phase { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current step number.
    /// </summary>
    public int CurrentStep { get; set; }

    /// <summary>
    /// Gets or sets the total number of steps.
    /// </summary>
    public int TotalSteps { get; set; }

    /// <summary>
    /// Gets or sets the overall progress percentage (0-100).
    /// </summary>
    public double OverallProgressPercent { get; set; }

    /// <summary>
    /// Gets or sets the current step progress percentage (0-100).
    /// </summary>
    public double StepProgressPercent { get; set; }

    /// <summary>
    /// Gets or sets the current status message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the current operation is indeterminate.
    /// </summary>
    public bool IsIndeterminate { get; set; }

    /// <summary>
    /// Gets or sets the bytes transferred so far.
    /// </summary>
    public long BytesTransferred { get; set; }

    /// <summary>
    /// Gets or sets the estimated total bytes.
    /// </summary>
    public long? TotalBytes { get; set; }

    /// <summary>
    /// Creates progress for validation phase.
    /// </summary>
    public static MigrationProgress Validating(string message = "Validating configuration...") => new()
    {
        Phase = "Validation",
        CurrentStep = 1,
        TotalSteps = 4,
        OverallProgressPercent = 5,
        Message = message
    };

    /// <summary>
    /// Creates progress for clone phase.
    /// </summary>
    public static MigrationProgress Cloning(double percent, string message) => new()
    {
        Phase = "Cloning",
        CurrentStep = 2,
        TotalSteps = 4,
        OverallProgressPercent = 5 + (percent * 0.45),
        StepProgressPercent = percent,
        Message = message
    };

    /// <summary>
    /// Creates progress for push phase.
    /// </summary>
    public static MigrationProgress Pushing(double percent, string message) => new()
    {
        Phase = "Pushing",
        CurrentStep = 3,
        TotalSteps = 4,
        OverallProgressPercent = 50 + (percent * 0.45),
        StepProgressPercent = percent,
        Message = message
    };

    /// <summary>
    /// Creates progress for finalization phase.
    /// </summary>
    public static MigrationProgress Finalizing(string message = "Finalizing migration...") => new()
    {
        Phase = "Finalizing",
        CurrentStep = 4,
        TotalSteps = 4,
        OverallProgressPercent = 95,
        Message = message
    };

    /// <summary>
    /// Creates progress for completion.
    /// </summary>
    public static MigrationProgress Completed(string message = "Migration completed successfully!") => new()
    {
        Phase = "Completed",
        CurrentStep = 4,
        TotalSteps = 4,
        OverallProgressPercent = 100,
        Message = message
    };
}

/// <summary>
/// Defines the contract for the repository migrator.
/// </summary>
public interface IRepoMigrator
{
    /// <summary>
    /// Migrates a repository from source to destination.
    /// </summary>
    /// <param name="config">The migration configuration.</param>
    /// <param name="progress">Progress callback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The migration result.</returns>
    Task<MigrationResult> MigrateAsync(
        MigrationConfig config,
        IProgress<MigrationProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a migration configuration.
    /// </summary>
    /// <param name="config">The migration configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of validation errors (empty if valid).</returns>
    Task<IReadOnlyList<string>> ValidateConfigurationAsync(
        MigrationConfig config,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estimates the migration duration.
    /// </summary>
    /// <param name="config">The migration configuration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Estimated duration.</returns>
    Task<TimeSpan?> EstimateDurationAsync(
        MigrationConfig config,
        CancellationToken cancellationToken = default);
}
