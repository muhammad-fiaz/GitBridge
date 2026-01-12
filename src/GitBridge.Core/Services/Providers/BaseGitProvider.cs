using System.Net.Http;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Base class for Git providers with common functionality.
/// </summary>
public abstract class BaseGitProvider : IGitProvider
{
    protected readonly ILogger Logger;
    protected readonly HttpClient HttpClient;
    protected ProviderConfig _config = new();

    protected BaseGitProvider(ILogger logger, IHttpClientFactory httpClientFactory)
    {
        Logger = logger;
        HttpClient = httpClientFactory.CreateClient(GetType().Name);
    }

    public abstract ProviderType ProviderType { get; }

    public ProviderConfig Configuration => _config;

    public virtual ProviderCapabilities Capabilities { get; protected set; } = new();

    public virtual void Initialize(ProviderConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public abstract Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default);

    public abstract Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default);

    public abstract Task<IReadOnlyList<RepositoryInfo>> ListRepositoriesAsync(string owner, string? token, CancellationToken cancellationToken = default);

    public abstract Task<RepositoryInfo> CreateRepositoryAsync(string owner, string name, string? description, bool isPrivate, string? token, CancellationToken cancellationToken = default);

    public abstract Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default);

    public virtual string GetAuthenticatedCloneUrl(RepositoryInfo repository, string? token)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(repository.CloneUrl))
            return repository.CloneUrl ?? string.Empty;

        return BuildAuthenticatedUrl(repository.CloneUrl, token);
    }

    public virtual Task<ProviderCapabilities> RefreshCapabilitiesAsync(string? token, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Capabilities);
    }

    protected string BuildAuthenticatedUrl(string baseUrl, string? token)
    {
        if (string.IsNullOrEmpty(token))
            return baseUrl;

        try
        {
            var uri = new Uri(baseUrl);
            var builder = new UriBuilder(uri)
            {
                UserName = token,
                Password = "x-oauth-basic"
            };
            return builder.Uri.ToString();
        }
        catch
        {
            return baseUrl;
        }
    }

    protected void SetAuthorizationHeader(string? token, string scheme = "Bearer")
    {
        HttpClient.DefaultRequestHeaders.Authorization = null;
        if (!string.IsNullOrEmpty(token))
        {
            HttpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(scheme, token);
        }
    }

    protected static RepositoryInfo CreateRepositoryInfo(
        string name,
        string fullName,
        string cloneUrl,
        string? sshUrl,
        string? description,
        bool isPrivate,
        bool isFork,
        string? defaultBranch,
        long? sizeBytes,
        DateTimeOffset? createdAt,
        DateTimeOffset? updatedAt,
        string? owner = null)
    {
        return new RepositoryInfo
        {
            Name = name,
            FullName = fullName,
            CloneUrl = cloneUrl,
            SshUrl = sshUrl,
            Description = description,
            IsPrivate = isPrivate,
            IsFork = isFork,
            DefaultBranch = defaultBranch ?? "main",
            SizeBytes = sizeBytes,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            Owner = owner ?? string.Empty
        };
    }
}
