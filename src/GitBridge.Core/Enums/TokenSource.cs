namespace GitBridge.Core.Enums;

/// <summary>
/// Represents the source of an authentication token.
/// </summary>
public enum TokenSource
{
    /// <summary>
    /// Token is provided via CLI flag.
    /// </summary>
    Cli = 0,

    /// <summary>
    /// Token is retrieved from environment variable.
    /// </summary>
    Environment = 1,

    /// <summary>
    /// Token is stored in local database (encrypted).
    /// </summary>
    Database = 2,

    /// <summary>
    /// Token is retrieved from OS secure storage (e.g., Windows Credential Manager, macOS Keychain).
    /// </summary>
    SecureStorage = 3
}
