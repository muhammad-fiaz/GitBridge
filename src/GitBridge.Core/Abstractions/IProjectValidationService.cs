using GitBridge.Core.Models;

namespace GitBridge.Core.Abstractions;

/// <summary>
/// Service for validating local projects for Git migration.
/// </summary>
public interface IProjectValidationService
{
    /// <summary>
    /// Validates a single project directory.
    /// </summary>
    /// <param name="projectPath">The path to the project.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The validated local project.</returns>
    Task<LocalProject> ValidateProjectAsync(string projectPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates multiple project directories.
    /// </summary>
    /// <param name="projectPaths">The paths to the projects.</param>
    /// <param name="progress">Optional progress reporter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of validated local projects.</returns>
    Task<List<LocalProject>> ValidateProjectsAsync(
        IEnumerable<string> projectPaths,
        IProgress<(int current, int total, string projectName)>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Discovers Git repositories in a directory.
    /// </summary>
    /// <param name="rootPath">The root path to search.</param>
    /// <param name="includeSubdirectories">Whether to search subdirectories.</param>
    /// <param name="maxDepth">Maximum directory depth to search.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of discovered Git repository paths.</returns>
    Task<List<string>> DiscoverGitRepositoriesAsync(
        string rootPath,
        bool includeSubdirectories = true,
        int maxDepth = 3,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a directory contains a Git repository.
    /// </summary>
    /// <param name="directoryPath">The directory path.</param>
    /// <returns>True if the directory is a Git repository.</returns>
    bool IsGitRepository(string directoryPath);

    /// <summary>
    /// Gets detailed Git information for a repository.
    /// </summary>
    /// <param name="repositoryPath">The repository path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated local project with Git details.</returns>
    Task<LocalProject> GetGitDetailsAsync(string repositoryPath, CancellationToken cancellationToken = default);
}
