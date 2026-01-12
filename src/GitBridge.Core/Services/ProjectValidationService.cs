using GitBridge.Core.Abstractions;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for validating local projects for Git migration.
/// </summary>
public class ProjectValidationService : IProjectValidationService
{
    private readonly IGitEngine _gitEngine;
    private readonly ILogger<ProjectValidationService> _logger;

    public ProjectValidationService(IGitEngine gitEngine, ILogger<ProjectValidationService> logger)
    {
        _gitEngine = gitEngine ?? throw new ArgumentNullException(nameof(gitEngine));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<LocalProject> ValidateProjectAsync(string projectPath, CancellationToken cancellationToken = default)
    {
        var project = new LocalProject
        {
            Path = projectPath,
            Name = Path.GetFileName(projectPath) ?? projectPath,
            ValidationStatus = ProjectValidationStatus.Validating
        };

        try
        {
            if (!Directory.Exists(projectPath))
            {
                project.ValidationStatus = ProjectValidationStatus.Invalid;
                project.ValidationMessage = "Directory does not exist.";
                return project;
            }

            project.HasGitInitialized = IsGitRepository(projectPath);

            if (!project.HasGitInitialized)
            {
                project.ValidationStatus = ProjectValidationStatus.Invalid;
                project.ValidationMessage = "Not a Git repository. Git must be initialized before migration.";
                return project;
            }

            // Get detailed Git information
            project = await GetGitDetailsAsync(projectPath, cancellationToken);

            // Check for potential issues
            if (project.HasUncommittedChanges == true)
            {
                project.ValidationStatus = ProjectValidationStatus.Warning;
                project.ValidationMessage = "Repository has uncommitted changes. Consider committing or stashing changes before migration.";
            }
            else
            {
                project.ValidationStatus = ProjectValidationStatus.Valid;
                project.ValidationMessage = "Repository is ready for migration.";
            }

            project.IsSelected = project.ValidationStatus != ProjectValidationStatus.Invalid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating project at {Path}", projectPath);
            project.ValidationStatus = ProjectValidationStatus.Invalid;
            project.ValidationMessage = $"Error during validation: {ex.Message}";
        }

        return project;
    }

    /// <inheritdoc />
    public async Task<List<LocalProject>> ValidateProjectsAsync(
        IEnumerable<string> projectPaths,
        IProgress<(int current, int total, string projectName)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var paths = projectPaths.ToList();
        var projects = new List<LocalProject>();
        var total = paths.Count;

        for (var i = 0; i < paths.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var path = paths[i];
            var projectName = Path.GetFileName(path) ?? path;
            progress?.Report((i + 1, total, projectName));

            var project = await ValidateProjectAsync(path, cancellationToken);
            projects.Add(project);
        }

        return projects;
    }

    /// <inheritdoc />
    public async Task<List<string>> DiscoverGitRepositoriesAsync(
        string rootPath,
        bool includeSubdirectories = true,
        int maxDepth = 3,
        CancellationToken cancellationToken = default)
    {
        var repositories = new List<string>();

        if (!Directory.Exists(rootPath))
        {
            return repositories;
        }

        await Task.Run(() =>
        {
            DiscoverGitRepositoriesRecursive(rootPath, repositories, 0, maxDepth, includeSubdirectories, cancellationToken);
        }, cancellationToken);

        return repositories;
    }

    private void DiscoverGitRepositoriesRecursive(
        string currentPath,
        List<string> repositories,
        int currentDepth,
        int maxDepth,
        bool includeSubdirectories,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (currentDepth > maxDepth)
        {
            return;
        }

        try
        {
            // Check if current directory is a Git repository
            if (IsGitRepository(currentPath))
            {
                repositories.Add(currentPath);
                // Don't search inside Git repositories (avoid submodules)
                return;
            }

            if (!includeSubdirectories)
            {
                return;
            }

            // Search subdirectories
            foreach (var directory in Directory.GetDirectories(currentPath))
            {
                // Skip hidden directories and common non-project directories
                var dirName = Path.GetFileName(directory);
                if (dirName.StartsWith('.') ||
                    dirName.Equals("node_modules", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                    dirName.Equals("packages", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                DiscoverGitRepositoriesRecursive(directory, repositories, currentDepth + 1, maxDepth, true, cancellationToken);
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Skip directories we can't access
            _logger.LogDebug("Access denied to directory: {Path}", currentPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error scanning directory: {Path}", currentPath);
        }
    }

    /// <inheritdoc />
    public bool IsGitRepository(string directoryPath)
    {
        var gitDir = Path.Combine(directoryPath, ".git");
        return Directory.Exists(gitDir) || File.Exists(gitDir);
    }

    /// <inheritdoc />
    public async Task<LocalProject> GetGitDetailsAsync(string repositoryPath, CancellationToken cancellationToken = default)
    {
        var project = new LocalProject
        {
            Path = repositoryPath,
            Name = Path.GetFileName(repositoryPath) ?? repositoryPath,
            HasGitInitialized = IsGitRepository(repositoryPath)
        };

        if (!project.HasGitInitialized)
        {
            return project;
        }

        try
        {
            // Get current branch
            project.CurrentBranch = await _gitEngine.GetCurrentBranchAsync(repositoryPath, cancellationToken);

            // Get commit count
            var commitCount = await GetCommitCountAsync(repositoryPath, cancellationToken);
            project.CommitCount = commitCount;

            // Check for uncommitted changes
            project.HasUncommittedChanges = await _gitEngine.HasUncommittedChangesAsync(repositoryPath, cancellationToken);

            // Get remote URL
            project.RemoteUrl = await _gitEngine.GetRemoteUrlAsync(repositoryPath, "origin", cancellationToken);

            // Get repository size
            project.RepositorySize = GetDirectorySize(repositoryPath);

            // Get last commit date
            project.LastCommitDate = await GetLastCommitDateAsync(repositoryPath, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error getting Git details for {Path}", repositoryPath);
        }

        return project;
    }

    private async Task<int> GetCommitCountAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _gitEngine.ExecuteCommandAsync(
                repositoryPath,
                "rev-list --count HEAD",
                cancellationToken);

            if (result.Success && int.TryParse(result.Output?.Trim(), out var count))
            {
                return count;
            }
        }
        catch
        {
            // Ignore errors
        }

        return 0;
    }

    private async Task<DateTimeOffset?> GetLastCommitDateAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _gitEngine.ExecuteCommandAsync(
                repositoryPath,
                "log -1 --format=%ci",
                cancellationToken);

            if (result.Success && !string.IsNullOrWhiteSpace(result.Output))
            {
                if (DateTimeOffset.TryParse(result.Output.Trim(), out var date))
                {
                    return date;
                }
            }
        }
        catch
        {
            // Ignore errors
        }

        return null;
    }

    private static long GetDirectorySize(string directoryPath)
    {
        try
        {
            return new DirectoryInfo(directoryPath)
                .EnumerateFiles("*", SearchOption.AllDirectories)
                .Sum(f => f.Length);
        }
        catch
        {
            return 0;
        }
    }
}
