using System.Net.Http.Json;
using System.Text.Json;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Codeberg provider implementation (Gitea-based).
/// </summary>
public sealed class CodebergProvider : BaseGitProvider
{
    private const string DefaultApiBaseUrl = "https://codeberg.org/api/v1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public CodebergProvider(ILogger<CodebergProvider> logger, IHttpClientFactory httpClientFactory)
        : base(logger, httpClientFactory)
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "GitBridge/1.0");
    }

    public override ProviderType ProviderType => ProviderType.Codeberg;

    public override ProviderCapabilities Capabilities { get; protected set; } = ProviderCapabilities.CreateDefault(ProviderType.Codeberg);

    private string GetApiBaseUrl()
    {
        var baseUrl = _config.BaseUrl ?? DefaultApiBaseUrl;
        if (!baseUrl.EndsWith("/api/v1"))
        {
            baseUrl = baseUrl.TrimEnd('/') + "/api/v1";
        }
        return baseUrl;
    }

    public override async Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            Logger.LogWarning("No token provided for Codeberg authentication");
            return false;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/user");
            request.Headers.Add("Authorization", $"token {token}");

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<GiteaUser>(JsonOptions, cancellationToken);
                Logger.LogInformation("Codeberg authentication valid for user: {Username}", user?.Login);
                return true;
            }

            Logger.LogWarning("Codeberg authentication failed with status: {Status}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Codeberg authentication validation failed");
            return false;
        }
    }

    public override async Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/repos/{owner}/{name}");
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Add("Authorization", $"token {token}");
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

            var repo = await response.Content.ReadFromJsonAsync<GiteaRepository>(JsonOptions, cancellationToken);
            return repo is not null ? MapToRepositoryInfo(repo) : null;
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
            var url = $"{GetApiBaseUrl()}/users/{owner}/repos?limit=100";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Add("Authorization", $"token {token}");
            }

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("Failed to list repositories: {Status} - {Error}", response.StatusCode, error);
                return [];
            }

            var repos = await response.Content.ReadFromJsonAsync<List<GiteaRepository>>(JsonOptions, cancellationToken);
            return repos?.Select(MapToRepositoryInfo).ToList() ?? [];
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
            throw new InvalidOperationException("Token required to create repositories on Codeberg");
        }

        var createRequest = new GiteaCreateRepoRequest
        {
            Name = name,
            Description = description ?? string.Empty,
            Private = isPrivate,
            AutoInit = false
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{GetApiBaseUrl()}/user/repos");
        request.Headers.Add("Authorization", $"token {token}");
        request.Content = JsonContent.Create(createRequest, options: JsonOptions);

        var response = await HttpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to create repository: {response.StatusCode} - {error}");
        }

        var repo = await response.Content.ReadFromJsonAsync<GiteaRepository>(JsonOptions, cancellationToken);
        return MapToRepositoryInfo(repo!);
    }

    public override async Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var repo = await GetRepositoryAsync(owner, name, token, cancellationToken);
        return repo is not null;
    }

    private RepositoryInfo MapToRepositoryInfo(GiteaRepository repo)
    {
        return CreateRepositoryInfo(
            name: repo.Name,
            fullName: repo.FullName,
            cloneUrl: repo.CloneUrl,
            sshUrl: repo.SshUrl,
            description: repo.Description,
            isPrivate: repo.Private,
            isFork: repo.Fork,
            defaultBranch: repo.DefaultBranch,
            sizeBytes: repo.Size * 1024, // Gitea returns size in KB
            createdAt: repo.CreatedAt,
            updatedAt: repo.UpdatedAt,
            owner: repo.Owner?.Login);
    }

    #region Gitea DTOs

    private sealed class GiteaUser
    {
        public long Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string? Email { get; set; }
    }

    private sealed class GiteaRepository
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool Private { get; set; }
        public bool Fork { get; set; }
        public string CloneUrl { get; set; } = string.Empty;
        public string? SshUrl { get; set; }
        public string DefaultBranch { get; set; } = "main";
        public long Size { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public GiteaOwner? Owner { get; set; }
    }

    private sealed class GiteaOwner
    {
        public long Id { get; set; }
        public string Login { get; set; } = string.Empty;
    }

    private sealed class GiteaCreateRepoRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool Private { get; set; }
        public bool AutoInit { get; set; }
    }

    #endregion
}
