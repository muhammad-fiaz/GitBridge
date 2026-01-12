using GitBridge.Core.Enums;

namespace GitBridge.Core.Models;

/// <summary>
/// Represents configuration for a Git provider.
/// </summary>
public sealed class ProviderConfig
{
    /// <summary>
    /// Gets or sets the unique identifier.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the provider type.
    /// </summary>
    public ProviderType ProviderType { get; set; }

    /// <summary>
    /// Gets or sets the base URL for the provider.
    /// For GitHub: https://github.com
    /// For GitLab: https://gitlab.com
    /// For custom: user-specified
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the API base URL (if different from BaseUrl).
    /// </summary>
    public string? ApiBaseUrl { get; set; }

    /// <summary>
    /// Gets or sets custom headers for API requests.
    /// Headers should NOT contain raw secrets - use placeholders like ${TOKEN}.
    /// </summary>
    public Dictionary<string, string> CustomHeaders { get; set; } = new();

    /// <summary>
    /// Gets or sets the associated authentication configuration ID.
    /// </summary>
    public Guid? AuthConfigId { get; set; }

    /// <summary>
    /// Gets or sets the provider capabilities.
    /// </summary>
    public ProviderCapabilities? Capabilities { get; set; }

    /// <summary>
    /// Gets or sets whether this is the default provider for its type.
    /// </summary>
    public bool IsDefault { get; set; }

    /// <summary>
    /// Gets or sets when this configuration was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Gets or sets when this configuration was last modified.
    /// </summary>
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Creates a default GitHub provider configuration.
    /// </summary>
    public static ProviderConfig CreateGitHub() => new()
    {
        Name = "GitHub",
        ProviderType = ProviderType.GitHub,
        BaseUrl = "https://github.com",
        ApiBaseUrl = "https://api.github.com",
        CustomHeaders = new Dictionary<string, string>
        {
            ["Authorization"] = "Bearer ${TOKEN}",
            ["Accept"] = "application/vnd.github+json",
            ["X-GitHub-Api-Version"] = "2022-11-28"
        },
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.GitHub),
        IsDefault = true
    };

    /// <summary>
    /// Creates a default GitLab provider configuration.
    /// </summary>
    public static ProviderConfig CreateGitLab(string baseUrl = "https://gitlab.com") => new()
    {
        Name = "GitLab",
        ProviderType = ProviderType.GitLab,
        BaseUrl = baseUrl,
        ApiBaseUrl = $"{baseUrl}/api/v4",
        CustomHeaders = new Dictionary<string, string>
        {
            ["PRIVATE-TOKEN"] = "${TOKEN}"
        },
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.GitLab),
        IsDefault = true
    };

    /// <summary>
    /// Creates a default Bitbucket provider configuration.
    /// </summary>
    public static ProviderConfig CreateBitbucket() => new()
    {
        Name = "Bitbucket",
        ProviderType = ProviderType.Bitbucket,
        BaseUrl = "https://bitbucket.org",
        ApiBaseUrl = "https://api.bitbucket.org/2.0",
        CustomHeaders = new Dictionary<string, string>
        {
            ["Authorization"] = "Bearer ${TOKEN}"
        },
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.Bitbucket),
        IsDefault = true
    };

    /// <summary>
    /// Creates a default Codeberg provider configuration.
    /// </summary>
    public static ProviderConfig CreateCodeberg() => new()
    {
        Name = "Codeberg",
        ProviderType = ProviderType.Codeberg,
        BaseUrl = "https://codeberg.org",
        ApiBaseUrl = "https://codeberg.org/api/v1",
        CustomHeaders = new Dictionary<string, string>
        {
            ["Authorization"] = "token ${TOKEN}"
        },
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.Codeberg),
        IsDefault = true
    };

    /// <summary>
    /// Creates a local filesystem provider configuration.
    /// </summary>
    public static ProviderConfig CreateLocal(string basePath) => new()
    {
        Name = "Local",
        ProviderType = ProviderType.Local,
        BaseUrl = basePath,
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.Local),
        IsDefault = true
    };

    /// <summary>
    /// Creates a custom provider configuration.
    /// </summary>
    public static ProviderConfig CreateCustom(
        string name,
        string baseUrl,
        string? apiBaseUrl = null,
        Dictionary<string, string>? headers = null) => new()
    {
        Name = name,
        ProviderType = ProviderType.Custom,
        BaseUrl = baseUrl,
        ApiBaseUrl = apiBaseUrl ?? baseUrl,
        CustomHeaders = headers ?? new Dictionary<string, string>
        {
            ["Authorization"] = "Bearer ${TOKEN}"
        },
        Capabilities = ProviderCapabilities.CreateDefault(ProviderType.Custom)
    };
}
