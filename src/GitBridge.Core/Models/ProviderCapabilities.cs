using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents the capabilities of a Git provider.
/// </summary>
public sealed class ProviderCapabilities
{
    /// <summary>
    /// Gets or sets whether the provider supports mirror operations.
    /// </summary>
    public bool SupportsMirror { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the provider supports bare repositories.
    /// </summary>
    public bool SupportsBare { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the provider supports creating repositories via API.
    /// </summary>
    public bool SupportsCreateRepository { get; set; }

    /// <summary>
    /// Gets or sets whether the provider supports deleting repositories via API.
    /// </summary>
    public bool SupportsDeleteRepository { get; set; }

    /// <summary>
    /// Gets or sets whether the provider supports listing repositories via API.
    /// </summary>
    public bool SupportsListRepositories { get; set; }

    /// <summary>
    /// Gets or sets whether the provider supports webhooks.
    /// </summary>
    public bool SupportsWebhooks { get; set; }

    /// <summary>
    /// Gets or sets whether the provider supports LFS (Large File Storage).
    /// </summary>
    public bool SupportsLfs { get; set; }

    /// <summary>
    /// Gets or sets the API rate limit per hour (0 = unlimited).
    /// </summary>
    public int ApiRateLimitPerHour { get; set; }

    /// <summary>
    /// Gets or sets the maximum repository size in bytes (0 = unlimited).
    /// </summary>
    public long MaxRepositorySizeBytes { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when capabilities were last refreshed.
    /// </summary>
    public DateTimeOffset? LastRefreshed { get; set; }

    /// <summary>
    /// Creates default capabilities for a given provider type.
    /// </summary>
    public static ProviderCapabilities CreateDefault(ProviderType providerType) => providerType switch
    {
        ProviderType.GitHub => new ProviderCapabilities
        {
            SupportsMirror = true,
            SupportsBare = true,
            SupportsCreateRepository = true,
            SupportsDeleteRepository = true,
            SupportsListRepositories = true,
            SupportsWebhooks = true,
            SupportsLfs = true,
            ApiRateLimitPerHour = 5000,
            MaxRepositorySizeBytes = 5L * 1024 * 1024 * 1024 // 5 GB
        },
        ProviderType.GitLab => new ProviderCapabilities
        {
            SupportsMirror = true,
            SupportsBare = true,
            SupportsCreateRepository = true,
            SupportsDeleteRepository = true,
            SupportsListRepositories = true,
            SupportsWebhooks = true,
            SupportsLfs = true,
            ApiRateLimitPerHour = 0, // Unlimited by default for self-hosted
            MaxRepositorySizeBytes = 0 // Unlimited by default
        },
        ProviderType.Bitbucket => new ProviderCapabilities
        {
            SupportsMirror = true,
            SupportsBare = true,
            SupportsCreateRepository = true,
            SupportsDeleteRepository = true,
            SupportsListRepositories = true,
            SupportsWebhooks = true,
            SupportsLfs = true,
            ApiRateLimitPerHour = 1000,
            MaxRepositorySizeBytes = 4L * 1024 * 1024 * 1024 // 4 GB
        },
        ProviderType.Codeberg => new ProviderCapabilities
        {
            SupportsMirror = true,
            SupportsBare = true,
            SupportsCreateRepository = true,
            SupportsDeleteRepository = true,
            SupportsListRepositories = true,
            SupportsWebhooks = true,
            SupportsLfs = true,
            ApiRateLimitPerHour = 0,
            MaxRepositorySizeBytes = 1L * 1024 * 1024 * 1024 // 1 GB
        },
        ProviderType.Local => new ProviderCapabilities
        {
            SupportsMirror = true,
            SupportsBare = true,
            SupportsCreateRepository = true,
            SupportsDeleteRepository = true,
            SupportsListRepositories = true,
            SupportsWebhooks = false,
            SupportsLfs = true,
            ApiRateLimitPerHour = 0,
            MaxRepositorySizeBytes = 0
        },
        _ => new ProviderCapabilities()
    };
}
