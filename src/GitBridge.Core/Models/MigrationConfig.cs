using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents configuration for a migration operation.
/// </summary>
public sealed class MigrationConfig
{
    /// <summary>
    /// Gets or sets the source provider configuration.
    /// </summary>
    public required ProviderConfig SourceProvider { get; set; }

    /// <summary>
    /// Gets or sets the destination provider configuration.
    /// </summary>
    public required ProviderConfig DestinationProvider { get; set; }

    /// <summary>
    /// Gets or sets the source repository information.
    /// </summary>
    public required RepositoryInfo SourceRepository { get; set; }

    /// <summary>
    /// Gets or sets the destination repository information.
    /// </summary>
    public required RepositoryInfo DestinationRepository { get; set; }

    /// <summary>
    /// Gets or sets the Git operation mode.
    /// </summary>
    public GitOperationMode OperationMode { get; set; } = GitOperationMode.Clone;

    /// <summary>
    /// Gets or sets whether to create the destination repository if it doesn't exist.
    /// </summary>
    public bool CreateDestinationIfNotExists { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to delete the source repository after successful migration.
    /// </summary>
    public bool DeleteSourceAfterMigration { get; set; }

    /// <summary>
    /// Gets or sets the temporary directory for clone operations.
    /// </summary>
    public string? TempDirectory { get; set; }

    /// <summary>
    /// Gets or sets whether to preserve the temporary clone after migration.
    /// </summary>
    public bool PreserveTempClone { get; set; }

    /// <summary>
    /// Gets or sets the source authentication token (for CLI usage, never stored).
    /// </summary>
    public string? SourceToken { get; set; }

    /// <summary>
    /// Gets or sets the destination authentication token (for CLI usage, never stored).
    /// </summary>
    public string? DestinationToken { get; set; }

    /// <summary>
    /// Gets the migration direction based on provider types.
    /// </summary>
    public MigrationDirection Direction
    {
        get
        {
            bool sourceIsLocal = SourceProvider.ProviderType == ProviderType.Local;
            bool destIsLocal = DestinationProvider.ProviderType == ProviderType.Local;

            return (sourceIsLocal, destIsLocal) switch
            {
                (true, true) => MigrationDirection.LocalToLocal,
                (true, false) => MigrationDirection.LocalToProvider,
                (false, true) => MigrationDirection.ProviderToLocal,
                (false, false) => MigrationDirection.ProviderToProvider
            };
        }
    }
}
