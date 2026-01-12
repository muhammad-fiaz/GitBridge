namespace GitBridge.Core.Models;

/// <summary>
/// Represents information about a Git repository.
/// </summary>
public sealed class RepositoryInfo
{
    /// <summary>
    /// Gets or sets the repository name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the full repository name (e.g., "owner/repo").
    /// </summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the owner/organization name.
    /// </summary>
    public string Owner { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the clone URL (HTTPS).
    /// </summary>
    public string CloneUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the SSH clone URL.
    /// </summary>
    public string? SshUrl { get; set; }

    /// <summary>
    /// Gets or sets the repository description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the default branch name.
    /// </summary>
    public string DefaultBranch { get; set; } = "main";

    /// <summary>
    /// Gets or sets whether the repository is private.
    /// </summary>
    public bool IsPrivate { get; set; }

    /// <summary>
    /// Gets or sets whether the repository is a fork.
    /// </summary>
    public bool IsFork { get; set; }

    /// <summary>
    /// Gets or sets the repository size in bytes.
    /// </summary>
    public long? SizeBytes { get; set; }

    /// <summary>
    /// Gets or sets when the repository was created.
    /// </summary>
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets when the repository was last updated.
    /// </summary>
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets when the repository was last pushed to.
    /// </summary>
    public DateTimeOffset? PushedAt { get; set; }

    /// <summary>
    /// Gets or sets the local path (for local repositories).
    /// </summary>
    public string? LocalPath { get; set; }

    /// <summary>
    /// Creates a repository info from a local path.
    /// </summary>
    public static RepositoryInfo FromLocalPath(string path)
    {
        var directoryName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return new RepositoryInfo
        {
            Name = directoryName,
            FullName = directoryName,
            CloneUrl = path,
            LocalPath = path,
            DefaultBranch = "main"
        };
    }

    /// <summary>
    /// Creates a repository info from a clone URL.
    /// </summary>
    public static RepositoryInfo FromCloneUrl(string cloneUrl)
    {
        var uri = new Uri(cloneUrl.TrimEnd('/'));
        var pathParts = uri.AbsolutePath.Trim('/').Split('/');

        string owner = pathParts.Length > 1 ? pathParts[^2] : string.Empty;
        string name = pathParts.Length > 0 ? pathParts[^1].Replace(".git", "") : string.Empty;

        return new RepositoryInfo
        {
            Name = name,
            FullName = $"{owner}/{name}",
            Owner = owner,
            CloneUrl = cloneUrl
        };
    }
}
