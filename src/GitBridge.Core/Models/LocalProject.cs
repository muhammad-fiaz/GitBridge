namespace GitBridge.Core.Models;

/// <summary>
/// Represents a local project for migration.
/// </summary>
public class LocalProject
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the project path.
    /// </summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the project name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the project has Git initialized.
    /// </summary>
    public bool HasGitInitialized { get; set; }

    /// <summary>
    /// Gets or sets whether the project is selected for migration.
    /// </summary>
    public bool IsSelected { get; set; }

    /// <summary>
    /// Gets or sets the validation status.
    /// </summary>
    public ProjectValidationStatus ValidationStatus { get; set; }

    /// <summary>
    /// Gets or sets the validation message.
    /// </summary>
    public string? ValidationMessage { get; set; }

    /// <summary>
    /// Gets or sets the last commit date if Git is initialized.
    /// </summary>
    public DateTimeOffset? LastCommitDate { get; set; }

    /// <summary>
    /// Gets or sets the number of commits in the repository.
    /// </summary>
    public int? CommitCount { get; set; }

    /// <summary>
    /// Gets or sets the repository size in bytes.
    /// </summary>
    public long? RepositorySize { get; set; }

    /// <summary>
    /// Gets or sets the current branch name.
    /// </summary>
    public string? CurrentBranch { get; set; }

    /// <summary>
    /// Gets or sets whether the project has uncommitted changes.
    /// </summary>
    public bool? HasUncommittedChanges { get; set; }

    /// <summary>
    /// Gets or sets the remote URL if configured.
    /// </summary>
    public string? RemoteUrl { get; set; }
}

/// <summary>
/// Represents the validation status of a project.
/// </summary>
public enum ProjectValidationStatus
{
    /// <summary>
    /// Not validated yet.
    /// </summary>
    NotValidated,

    /// <summary>
    /// Validation in progress.
    /// </summary>
    Validating,

    /// <summary>
    /// Project is valid for migration.
    /// </summary>
    Valid,

    /// <summary>
    /// Project has a warning but can still be migrated.
    /// </summary>
    Warning,

    /// <summary>
    /// Project cannot be migrated (e.g., no Git initialized).
    /// </summary>
    Invalid,

    /// <summary>
    /// Project was skipped by user.
    /// </summary>
    Skipped
}
