using System.Net.Http.Json;
using System.Text.Json;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// GitLab provider implementation.
/// </summary>
public sealed class GitLabProvider : BaseGitProvider
{
    private const string DefaultApiBaseUrl = "https://gitlab.com/api/v4";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public GitLabProvider(ILogger<GitLabProvider> logger, IHttpClientFactory httpClientFactory)
        : base(logger, httpClientFactory)
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "GitBridge/1.0");
    }

    public override ProviderType ProviderType => ProviderType.GitLab;

    public override ProviderCapabilities Capabilities { get; protected set; } = ProviderCapabilities.CreateDefault(ProviderType.GitLab);

    private string GetApiBaseUrl()
    {
        var baseUrl = _config.BaseUrl ?? DefaultApiBaseUrl;
        if (!baseUrl.EndsWith("/api/v4"))
        {
            baseUrl = baseUrl.TrimEnd('/') + "/api/v4";
        }
        return baseUrl;
    }

    public override async Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            Logger.LogWarning("No token provided for GitLab authentication");
            return false;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/user");
            request.Headers.Add("PRIVATE-TOKEN", token);

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<GitLabUser>(JsonOptions, cancellationToken);
                Logger.LogInformation("GitLab authentication valid for user: {Username}", user?.Username);
                return true;
            }

            Logger.LogWarning("GitLab authentication failed with status: {Status}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "GitLab authentication validation failed");
            return false;
        }
    }

    public override async Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        try
        {
            var projectPath = Uri.EscapeDataString($"{owner}/{name}");
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/projects/{projectPath}");
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Add("PRIVATE-TOKEN", token);
            }

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    Logger.LogDebug("Repository not found: {Owner}/{Name}", owner, name);
                    return null;
                }

                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("Failed to get repository {Owner}/{Name}: {Status} - {Error}",
                    owner, name, response.StatusCode, error);
                return null;
            }

            var project = await response.Content.ReadFromJsonAsync<GitLabProject>(JsonOptions, cancellationToken);
            return project is not null ? MapToRepositoryInfo(project) : null;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error getting repository: {Owner}/{Name}", owner, name);
            return null;
        }
    }

    public override async Task<IReadOnlyList<RepositoryInfo>> ListRepositoriesAsync(string owner, string? token, CancellationToken cancellationToken = default)
    {
        try
        {
            var encodedOwner = Uri.EscapeDataString(owner);
            var url = $"{GetApiBaseUrl()}/groups/{encodedOwner}/projects?per_page=100&order_by=updated_at";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Add("PRIVATE-TOKEN", token);
            }

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("Failed to list repositories: {Status} - {Error}", response.StatusCode, error);
                return [];
            }

            var projects = await response.Content.ReadFromJsonAsync<List<GitLabProject>>(JsonOptions, cancellationToken);
            return projects?.Select(MapToRepositoryInfo).ToList() ?? [];
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error listing repositories for owner: {Owner}", owner);
            return [];
        }
    }

    public override async Task<RepositoryInfo> CreateRepositoryAsync(string owner, string name, string? description, bool isPrivate, string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new InvalidOperationException("Token required to create repositories on GitLab");
        }

        var createRequest = new GitLabCreateProjectRequest
        {
            Name = name,
            Description = description ?? string.Empty,
            Visibility = isPrivate ? "private" : "public",
            InitializeWithReadme = false
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{GetApiBaseUrl()}/projects");
        request.Headers.Add("PRIVATE-TOKEN", token);
        request.Content = JsonContent.Create(createRequest, options: JsonOptions);

        var response = await HttpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to create repository: {response.StatusCode} - {error}");
        }

        var project = await response.Content.ReadFromJsonAsync<GitLabProject>(JsonOptions, cancellationToken);
        return MapToRepositoryInfo(project!);
    }

    public override async Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var repo = await GetRepositoryAsync(owner, name, token, cancellationToken);
        return repo is not null;
    }

    public override string GetAuthenticatedCloneUrl(RepositoryInfo repository, string? token)
    {
        var cloneUrl = repository.CloneUrl ?? string.Empty;

        if (!string.IsNullOrEmpty(token))
        {
            try
            {
                var uri = new Uri(cloneUrl);
                var builder = new UriBuilder(uri)
                {
                    UserName = "oauth2",
                    Password = token
                };
                cloneUrl = builder.Uri.ToString();
            }
            catch
            {
                return base.GetAuthenticatedCloneUrl(repository, token);
            }
        }

        return cloneUrl;
    }

    private RepositoryInfo MapToRepositoryInfo(GitLabProject project)
    {
        return CreateRepositoryInfo(
            name: project.Name,
            fullName: project.PathWithNamespace,
            cloneUrl: project.HttpUrlToRepo,
            sshUrl: project.SshUrlToRepo,
            description: project.Description,
            isPrivate: project.Visibility != "public",
            isFork: project.ForkedFromProject is not null,
            defaultBranch: project.DefaultBranch,
            sizeBytes: project.Statistics?.RepositorySize,
            createdAt: project.CreatedAt,
            updatedAt: project.LastActivityAt,
            owner: project.Namespace?.Path);
    }

    #region GitLab DTOs

    private sealed class GitLabUser
    {
        public long Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? Email { get; set; }
    }

    private sealed class GitLabProject
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PathWithNamespace { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Visibility { get; set; } = "private";
        public string HttpUrlToRepo { get; set; } = string.Empty;
        public string? SshUrlToRepo { get; set; }
        public string DefaultBranch { get; set; } = "main";
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset LastActivityAt { get; set; }
        public GitLabForkedProject? ForkedFromProject { get; set; }
        public GitLabNamespace? Namespace { get; set; }
        public GitLabStatistics? Statistics { get; set; }
    }

    private sealed class GitLabForkedProject
    {
        public long Id { get; set; }
    }

    private sealed class GitLabNamespace
    {
        public long Id { get; set; }
        public string Path { get; set; } = string.Empty;
    }

    private sealed class GitLabStatistics
    {
        public long RepositorySize { get; set; }
    }

    private sealed class GitLabCreateProjectRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Visibility { get; set; } = "private";
        public bool InitializeWithReadme { get; set; }
    }

    #endregion
}
