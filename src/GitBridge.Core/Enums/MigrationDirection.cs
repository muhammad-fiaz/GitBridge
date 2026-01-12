namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the direction of a migration operation.
/// </summary>
public enum MigrationDirection
{
    /// <summary>
    /// Provider to Provider migration.
    /// </summary>
    ProviderToProvider = 0,

    /// <summary>
    /// Provider to Local migration.
    /// </summary>
    ProviderToLocal = 1,

    /// <summary>
    /// Local to Provider migration.
    /// </summary>
    LocalToProvider = 2,

    /// <summary>
    /// Local to Local migration.
    /// </summary>
    LocalToLocal = 3
}
