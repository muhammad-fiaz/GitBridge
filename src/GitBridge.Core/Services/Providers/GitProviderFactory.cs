using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Factory for creating Git provider instances.
/// </summary>
public sealed class GitProviderFactory : IGitProviderFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<GitProviderFactory> _logger;

    private static readonly IReadOnlyList<ProviderType> SupportedProviders = new[]
    {
        ProviderType.GitHub,
        ProviderType.GitLab,
        ProviderType.Bitbucket,
        ProviderType.Codeberg,
        ProviderType.Local,
        ProviderType.Custom
    };

    public GitProviderFactory(IServiceProvider serviceProvider, ILogger<GitProviderFactory> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public IGitProvider CreateProvider(ProviderConfig config)
    {
        _logger.LogDebug("Creating provider instance for type: {Type}", config.ProviderType);

        var provider = CreateProviderByType(config.ProviderType);
        return provider;
    }

    public IGitProvider CreateDefaultProvider(ProviderType providerType)
    {
        _logger.LogDebug("Creating default provider instance for type: {Type}", providerType);

        var config = new ProviderConfig
        {
            ProviderType = providerType,
            Name = providerType.ToString()
        };

        return CreateProvider(config);
    }

    public IReadOnlyList<ProviderType> GetSupportedProviderTypes()
    {
        return SupportedProviders;
    }

    /// <summary>
    /// Detects the provider type from a URL.
    /// </summary>
    public ProviderType DetectProviderType(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("URL cannot be empty", nameof(url));
        }

        // Check for local path
        if (IsLocalPath(url))
        {
            return ProviderType.Local;
        }

        // Normalize URL for comparison
        var normalizedUrl = url.ToLowerInvariant();

        // Check for known providers
        if (normalizedUrl.Contains("github.com"))
            return ProviderType.GitHub;

        if (normalizedUrl.Contains("gitlab.com"))
            return ProviderType.GitLab;

        if (normalizedUrl.Contains("bitbucket.org"))
            return ProviderType.Bitbucket;

        if (normalizedUrl.Contains("codeberg.org"))
            return ProviderType.Codeberg;

        // Default to custom for unknown URLs
        _logger.LogInformation("Unknown URL pattern '{Url}', defaulting to Custom provider", url);
        return ProviderType.Custom;
    }

    /// <summary>
    /// Parses a repository URL into owner and name components.
    /// </summary>
    public (string Owner, string Name) ParseRepositoryUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new ArgumentException("URL cannot be empty", nameof(url));
        }

        // Handle local paths
        if (IsLocalPath(url))
        {
            var dirInfo = new DirectoryInfo(url);
            var name = dirInfo.Name;
            var owner = dirInfo.Parent?.Name ?? string.Empty;
            return (owner, name);
        }

        // Handle Git URLs
        var path = ExtractPathFromUrl(url);

        // Remove .git suffix
        if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            path = path[..^4];
        }

        // Split into owner and name
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            throw new ArgumentException($"Unable to parse repository owner/name from URL: {url}", nameof(url));
        }

        return (parts[^2], parts[^1]);
    }

    private IGitProvider CreateProviderByType(ProviderType type)
    {
        return type switch
        {
            ProviderType.GitHub => _serviceProvider.GetRequiredService<GitHubProvider>(),
            ProviderType.GitLab => _serviceProvider.GetRequiredService<GitLabProvider>(),
            ProviderType.Bitbucket => _serviceProvider.GetRequiredService<BitbucketProvider>(),
            ProviderType.Codeberg => _serviceProvider.GetRequiredService<CodebergProvider>(),
            ProviderType.Local => _serviceProvider.GetRequiredService<LocalProvider>(),
            ProviderType.Custom => _serviceProvider.GetRequiredService<CustomProvider>(),
            _ => throw new NotSupportedException($"Provider type '{type}' is not supported")
        };
    }

    private static bool IsLocalPath(string path)
    {
        // Check for Windows paths (C:\, D:\, etc.) or UNC paths (\\server\share)
        if (Path.IsPathRooted(path))
            return true;

        // Check for Unix absolute paths
        if (path.StartsWith('/'))
            return true;

        // Check for relative paths without URL schemes
        if (!path.Contains("://") && !path.Contains('@'))
        {
            // Check if it's an existing directory
            return Directory.Exists(path);
        }

        return false;
    }

    private static string ExtractPathFromUrl(string url)
    {
        // Handle HTTPS URLs
        if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(url);
            return uri.AbsolutePath.TrimStart('/');
        }

        // Handle SSH URLs (git@host:owner/repo.git)
        if (url.Contains('@') && url.Contains(':'))
        {
            var colonIndex = url.IndexOf(':');
            return url[(colonIndex + 1)..];
        }

        // Handle git:// URLs
        if (url.StartsWith("git://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(url);
            return uri.AbsolutePath.TrimStart('/');
        }

        return url;
    }
}
