namespace GitBridge.Core.Abstractions;

/// <summary>
/// Service for retrieving system information.
/// </summary>
public interface ISystemInfoService
{
    /// <summary>
    /// Gets the application identifier.
    /// </summary>
    string AppId { get; }

    /// <summary>
    /// Gets the application version.
    /// </summary>
    string AppVersion { get; }

    /// <summary>
    /// Gets the operating system name.
    /// </summary>
    string OsName { get; }

    /// <summary>
    /// Gets the operating system version.
    /// </summary>
    string OsVersion { get; }

    /// <summary>
    /// Gets the operating system architecture (x64, ARM64, etc.).
    /// </summary>
    string OsArchitecture { get; }

    /// <summary>
    /// Gets the machine name.
    /// </summary>
    string MachineName { get; }

    /// <summary>
    /// Gets the processor count.
    /// </summary>
    int ProcessorCount { get; }

    /// <summary>
    /// Gets the total physical memory in bytes.
    /// </summary>
    long TotalPhysicalMemory { get; }

    /// <summary>
    /// Gets the .NET runtime version.
    /// </summary>
    string RuntimeVersion { get; }

    /// <summary>
    /// Gets the Git version if installed.
    /// </summary>
    /// <returns>Git version string or null if not installed.</returns>
    Task<string?> GetGitVersionAsync();

    /// <summary>
    /// Gets the installation date of the application.
    /// </summary>
    DateTime InstallDate { get; }

    /// <summary>
    /// Gets complete system information as a dictionary.
    /// </summary>
    /// <returns>Dictionary containing all system information.</returns>
    Task<Dictionary<string, string>> GetAllSystemInfoAsync();

    /// <summary>
    /// Generates the application configuration file.
    /// </summary>
    /// <param name="filePath">The path to save the config file.</param>
    /// <returns>True if successful.</returns>
    Task<bool> GenerateConfigFileAsync(string filePath);
}
