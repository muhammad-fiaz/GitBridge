using GitBridge.Core.Enums;

namespace GitBridge.Core.Abstractions;

/// <summary>
/// Represents progress information for Git operations.
/// </summary>
public sealed class GitProgress
{
    /// <summary>
    /// Gets or sets the current operation phase.
    /// </summary>
    public string Phase { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current progress percentage (0-100).
    /// </summary>
    public double ProgressPercent { get; set; }

    /// <summary>
    /// Gets or sets the number of objects processed.
    /// </summary>
    public int ObjectsProcessed { get; set; }

    /// <summary>
    /// Gets or sets the total number of objects.
    /// </summary>
    public int TotalObjects { get; set; }

    /// <summary>
    /// Gets or sets the bytes received/sent.
    /// </summary>
    public long BytesTransferred { get; set; }

    /// <summary>
    /// Gets or sets the current operation message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the operation is indeterminate.
    /// </summary>
    public bool IsIndeterminate { get; set; }
}

/// <summary>
/// Represents the result of a Git operation.
/// </summary>
public sealed class GitOperationResult
{
    /// <summary>
    /// Gets or sets whether the operation succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the exit code.
    /// </summary>
    public int ExitCode { get; set; }

    /// <summary>
    /// Gets or sets the standard output.
    /// </summary>
    public string StandardOutput { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the standard error.
    /// </summary>
    public string StandardError { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the operation duration.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the repository size in bytes (if applicable).
    /// </summary>
    public long? RepositorySizeBytes { get; set; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static GitOperationResult Succeeded(string output, TimeSpan duration, long? sizeBytes = null) => new()
    {
        Success = true,
        ExitCode = 0,
        StandardOutput = output,
        Duration = duration,
        RepositorySizeBytes = sizeBytes
    };

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    public static GitOperationResult Failed(int exitCode, string error, TimeSpan duration) => new()
    {
        Success = false,
        ExitCode = exitCode,
        StandardError = error,
        Duration = duration
    };
}

/// <summary>
/// Defines the contract for the Git engine.
/// </summary>
public interface IGitEngine
{
    /// <summary>
    /// Clones a repository.
    /// </summary>
    /// <param name="sourceUrl">The source URL (may include embedded credentials).</param>
    /// <param name="targetPath">The target path.</param>
    /// <param name="mode">The clone mode.</param>
    /// <param name="progress">Progress callback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The operation result.</returns>
    Task<GitOperationResult> CloneAsync(
        string sourceUrl,
        string targetPath,
        GitOperationMode mode,
        IProgress<GitProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Pushes a repository to a remote.
    /// </summary>
    /// <param name="repositoryPath">The local repository path.</param>
    /// <param name="remoteUrl">The remote URL (may include embedded credentials).</param>
    /// <param name="mode">The push mode.</param>
    /// <param name="progress">Progress callback.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The operation result.</returns>
    Task<GitOperationResult> PushAsync(
        string repositoryPath,
        string remoteUrl,
        GitOperationMode mode,
        IProgress<GitProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets a remote URL for a repository.
    /// </summary>
    /// <param name="repositoryPath">The local repository path.</param>
    /// <param name="remoteName">The remote name.</param>
    /// <param name="remoteUrl">The remote URL.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The operation result.</returns>
    Task<GitOperationResult> SetRemoteAsync(
        string repositoryPath,
        string remoteName,
        string remoteUrl,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the size of a repository.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The repository size in bytes.</returns>
    Task<long> GetRepositorySizeAsync(string repositoryPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if Git is available on the system.
    /// </summary>
    /// <returns>True if Git is available.</returns>
    Task<bool> IsGitAvailableAsync();

    /// <summary>
    /// Gets the Git version.
    /// </summary>
    /// <returns>The Git version string.</returns>
    Task<string> GetGitVersionAsync();

    /// <summary>
    /// Gets the path to the Git executable.
    /// </summary>
    /// <returns>The Git executable path.</returns>
    Task<string> GetGitPathAsync();

    /// <summary>
    /// Gets the current branch name.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current branch name.</returns>
    Task<string> GetCurrentBranchAsync(string repositoryPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the repository has uncommitted changes.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if there are uncommitted changes.</returns>
    Task<bool> HasUncommittedChangesAsync(string repositoryPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the remote URL for a repository.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="remoteName">The remote name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The remote URL or null if not configured.</returns>
    Task<string?> GetRemoteUrlAsync(string repositoryPath, string remoteName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a Git command in the specified repository.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="arguments">The Git command arguments.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The command result.</returns>
    Task<GitCommandResult> ExecuteCommandAsync(string repositoryPath, string arguments, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents the result of a Git command execution.
/// </summary>
public sealed class GitCommandResult
{
    /// <summary>
    /// Gets or sets whether the command succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the standard output.
    /// </summary>
    public string? Output { get; set; }

    /// <summary>
    /// Gets or sets the standard error.
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Gets or sets the exit code.
    /// </summary>
    public int ExitCode { get; set; }
}
