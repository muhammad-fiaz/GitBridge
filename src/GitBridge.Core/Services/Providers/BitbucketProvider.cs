using System.Net.Http.Json;
using System.Text.Json;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Bitbucket provider implementation.
/// </summary>
public sealed class BitbucketProvider : BaseGitProvider
{
    private const string DefaultApiBaseUrl = "https://api.bitbucket.org/2.0";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public BitbucketProvider(ILogger<BitbucketProvider> logger, IHttpClientFactory httpClientFactory)
        : base(logger, httpClientFactory)
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "GitBridge/1.0");
    }

    public override ProviderType ProviderType => ProviderType.Bitbucket;

    public override ProviderCapabilities Capabilities { get; protected set; } = ProviderCapabilities.CreateDefault(ProviderType.Bitbucket);

    private string GetApiBaseUrl() => _config.BaseUrl ?? DefaultApiBaseUrl;

    public override async Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            Logger.LogWarning("No token provided for Bitbucket authentication");
            return false;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/user");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<BitbucketUser>(JsonOptions, cancellationToken);
                Logger.LogInformation("Bitbucket authentication valid for user: {Username}", user?.Username);
                return true;
            }

            Logger.LogWarning("Bitbucket authentication failed with status: {Status}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Bitbucket authentication validation failed");
            return false;
        }
    }

    public override async Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}/repositories/{owner}/{name}");
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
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

            var repo = await response.Content.ReadFromJsonAsync<BitbucketRepository>(JsonOptions, cancellationToken);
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
            var url = $"{GetApiBaseUrl()}/repositories/{owner}?pagelen=100&sort=-updated_on";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("Failed to list repositories: {Status} - {Error}", response.StatusCode, error);
                return [];
            }

            var result = await response.Content.ReadFromJsonAsync<BitbucketPagedResult<BitbucketRepository>>(JsonOptions, cancellationToken);
            return result?.Values?.Select(MapToRepositoryInfo).ToList() ?? [];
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
            throw new InvalidOperationException("Token required to create repositories on Bitbucket");
        }

        var createRequest = new BitbucketCreateRepoRequest
        {
            Scm = "git",
            Name = name,
            Description = description ?? string.Empty,
            IsPrivate = isPrivate,
            ForkPolicy = "no_forks"
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{GetApiBaseUrl()}/repositories/{owner}/{name.ToLowerInvariant()}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(createRequest, options: JsonOptions);

        var response = await HttpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to create repository: {response.StatusCode} - {error}");
        }

        var repo = await response.Content.ReadFromJsonAsync<BitbucketRepository>(JsonOptions, cancellationToken);
        return MapToRepositoryInfo(repo!);
    }

    public override async Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var repo = await GetRepositoryAsync(owner, name, token, cancellationToken);
        return repo is not null;
    }

    private RepositoryInfo MapToRepositoryInfo(BitbucketRepository repo)
    {
        var cloneUrl = repo.Links?.Clone?.FirstOrDefault(c => c.Name == "https")?.Href ?? string.Empty;
        var sshUrl = repo.Links?.Clone?.FirstOrDefault(c => c.Name == "ssh")?.Href;

        return CreateRepositoryInfo(
            name: repo.Name,
            fullName: repo.FullName,
            cloneUrl: cloneUrl,
            sshUrl: sshUrl,
            description: repo.Description,
            isPrivate: repo.IsPrivate,
            isFork: repo.Parent is not null,
            defaultBranch: repo.MainBranch?.Name ?? "main",
            sizeBytes: repo.Size,
            createdAt: repo.CreatedOn,
            updatedAt: repo.UpdatedOn,
            owner: repo.Owner?.Username);
    }

    #region Bitbucket DTOs

    private sealed class BitbucketUser
    {
        public string? Uuid { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
    }

    private sealed class BitbucketRepository
    {
        public string? Uuid { get; set; }
        public string Name { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsPrivate { get; set; }
        public long Size { get; set; }
        public DateTimeOffset CreatedOn { get; set; }
        public DateTimeOffset UpdatedOn { get; set; }
        public BitbucketMainBranch? MainBranch { get; set; }
        public BitbucketOwner? Owner { get; set; }
        public BitbucketLinks? Links { get; set; }
        public BitbucketRepository? Parent { get; set; }
    }

    private sealed class BitbucketMainBranch
    {
        public string Name { get; set; } = "main";
    }

    private sealed class BitbucketOwner
    {
        public string? Uuid { get; set; }
        public string Username { get; set; } = string.Empty;
    }

    private sealed class BitbucketLinks
    {
        public List<BitbucketCloneLink>? Clone { get; set; }
    }

    private sealed class BitbucketCloneLink
    {
        public string Name { get; set; } = string.Empty;
        public string Href { get; set; } = string.Empty;
    }

    private sealed class BitbucketPagedResult<T>
    {
        public List<T>? Values { get; set; }
        public int Size { get; set; }
        public int Page { get; set; }
    }

    private sealed class BitbucketCreateRepoRequest
    {
        public string Scm { get; set; } = "git";
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsPrivate { get; set; }
        public string ForkPolicy { get; set; } = "no_forks";
    }

    #endregion
}
