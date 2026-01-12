using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents a destination profile for batch migrations.
/// Allows users to configure multiple destinations for multi-project migrations.
/// </summary>
public sealed class DestinationProfile
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the display name for this profile.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of this profile.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the provider type for destination.
    /// </summary>
    public ProviderType ProviderType { get; set; }

    /// <summary>
    /// Gets or sets the base URL for the destination provider.
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the owner/organization/namespace for the destination.
    /// </summary>
    public string DestinationOwner { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the destination path (for local destinations).
    /// </summary>
    public string? DestinationPath { get; set; }

    /// <summary>
    /// Gets or sets the associated authentication configuration ID.
    /// </summary>
    public Guid? AuthConfigId { get; set; }

    /// <summary>
    /// Gets or sets whether to create repositories if they don't exist.
    /// </summary>
    public bool CreateIfNotExists { get; set; } = true;

    /// <summary>
    /// Gets or sets whether created repositories should be private.
    /// </summary>
    public bool CreateAsPrivate { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use mirror mode for migrations.
    /// </summary>
    public bool UseMirrorMode { get; set; }

    /// <summary>
    /// Gets or sets the naming pattern for destination repositories.
    /// Supports placeholders: {name}, {owner}, {date}, {provider}
    /// </summary>
    public string NamingPattern { get; set; } = "{name}";

    /// <summary>
    /// Gets or sets whether this is the default profile.
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Gets or sets whether this profile is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Gets or sets the sort order for display.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets when this profile was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when this profile was last modified.
    /// </summary>
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when this profile was last used.
    /// </summary>
    public DateTimeOffset? LastUsedAt { get; set; }

    /// <summary>
    /// Gets or sets the number of times this profile has been used.
    /// </summary>
    public int UsageCount { get; set; }

    /// <summary>
    /// Gets the full destination URL or path.
    /// </summary>
    public string FullDestination => ProviderType == ProviderType.Local
        ? DestinationPath ?? string.Empty
        : $"{BaseUrl}/{DestinationOwner}";

    /// <summary>
    /// Gets a formatted name for the destination repository based on the naming pattern.
    /// </summary>
    /// <param name="projectName">The source project name.</param>
    /// <param name="sourceOwner">The source owner/organization.</param>
    /// <param name="sourceProvider">The source provider type.</param>
    /// <returns>The formatted destination name.</returns>
    public string GetFormattedName(string projectName, string? sourceOwner = null, ProviderType? sourceProvider = null)
    {
        return NamingPattern
            .Replace("{name}", projectName)
            .Replace("{owner}", sourceOwner ?? string.Empty)
            .Replace("{date}", DateTime.UtcNow.ToString("yyyyMMdd"))
            .Replace("{provider}", sourceProvider?.ToString()?.ToLowerInvariant() ?? string.Empty);
    }

    /// <summary>
    /// Creates a GitHub destination profile.
    /// </summary>
    public static DestinationProfile CreateGitHub(string owner, string name = "GitHub Backup") => new()
    {
        Name = name,
        ProviderType = ProviderType.GitHub,
        BaseUrl = "https://github.com",
        DestinationOwner = owner,
        Description = $"Migrate repositories to GitHub ({owner})"
    };

    /// <summary>
    /// Creates a GitLab destination profile.
    /// </summary>
    public static DestinationProfile CreateGitLab(string owner, string name = "GitLab Backup", string baseUrl = "https://gitlab.com") => new()
    {
        Name = name,
        ProviderType = ProviderType.GitLab,
        BaseUrl = baseUrl,
        DestinationOwner = owner,
        Description = $"Migrate repositories to GitLab ({owner})"
    };

    /// <summary>
    /// Creates a local destination profile.
    /// </summary>
    public static DestinationProfile CreateLocal(string path, string name = "Local Backup") => new()
    {
        Name = name,
        ProviderType = ProviderType.Local,
        DestinationPath = path,
        Description = $"Backup repositories locally to {path}"
    };
}
