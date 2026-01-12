using System.Net.Http.Json;
using System.Text.Json;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Custom provider for self-hosted Git services with configurable API endpoints.
/// Supports Gitea, Gogs, and similar Git hosting platforms.
/// </summary>
public sealed class CustomProvider : BaseGitProvider
{
    private string _apiStyle = "gitea";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public CustomProvider(ILogger<CustomProvider> logger, IHttpClientFactory httpClientFactory)
        : base(logger, httpClientFactory)
    {
        HttpClient.DefaultRequestHeaders.Add("User-Agent", "GitBridge/1.0");
    }

    public override ProviderType ProviderType => ProviderType.Custom;

    public override ProviderCapabilities Capabilities { get; protected set; } = ProviderCapabilities.CreateDefault(ProviderType.Custom);

    public override void Initialize(ProviderConfig config)
    {
        base.Initialize(config);
        _apiStyle = DetectApiStyle(config);
        Logger.LogInformation("Custom provider using API style: {Style}", _apiStyle);
    }

    private string GetApiBaseUrl()
    {
        if (string.IsNullOrEmpty(_config.BaseUrl))
        {
            throw new InvalidOperationException("Custom provider requires a BaseUrl");
        }
        return _config.BaseUrl.TrimEnd('/');
    }

    private string DetectApiStyle(ProviderConfig config)
    {
        // Check custom headers for clues
        if (config.CustomHeaders.ContainsKey("PRIVATE-TOKEN"))
            return "gitlab";

        if (config.CustomHeaders.TryGetValue("Authorization", out var auth))
        {
            if (auth.Contains("Bearer"))
                return "github";
            if (auth.Contains("token"))
                return "gitea";
        }

        var baseUrl = config.BaseUrl?.ToLowerInvariant() ?? "";

        if (baseUrl.Contains("gitlab"))
            return "gitlab";
        if (baseUrl.Contains("github"))
            return "github";

        return "gitea";
    }

    public override async Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            Logger.LogWarning("No token provided for Custom provider authentication");
            return false;
        }

        try
        {
            var userEndpoint = GetUserEndpoint();
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}{userEndpoint}");
            ConfigureRequest(request, token);

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                Logger.LogInformation("Custom provider authentication valid");
                return true;
            }

            Logger.LogWarning("Custom provider authentication failed with status: {Status}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Custom provider authentication validation failed");
            return false;
        }
    }

    public override async Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        try
        {
            var repoEndpoint = GetRepoEndpoint(owner, name);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}{repoEndpoint}");
            ConfigureRequest(request, token);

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

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseRepositoryInfo(json, owner);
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
            var listEndpoint = GetListReposEndpoint(owner);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{GetApiBaseUrl()}{listEndpoint}");
            ConfigureRequest(request, token);

            var response = await HttpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                Logger.LogWarning("Failed to list repositories: {Status} - {Error}", response.StatusCode, error);
                return [];
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseRepositoryList(json, owner);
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
            throw new InvalidOperationException("Token required to create repositories");
        }

        var createRequest = BuildCreateRepoRequest(name, description, isPrivate);
        var createEndpoint = GetCreateRepoEndpoint();

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{GetApiBaseUrl()}{createEndpoint}");
        ConfigureRequest(request, token);
        request.Content = JsonContent.Create(createRequest, options: JsonOptions);

        var response = await HttpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"Failed to create repository: {response.StatusCode} - {error}");
        }

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseRepositoryInfo(json, owner) ?? throw new InvalidOperationException("Failed to parse created repository");
    }

    public override async Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var repo = await GetRepositoryAsync(owner, name, token, cancellationToken);
        return repo is not null;
    }

    private void ConfigureRequest(HttpRequestMessage request, string? token)
    {
        if (string.IsNullOrEmpty(token))
            return;

        switch (_apiStyle)
        {
            case "github":
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                break;
            case "gitlab":
                request.Headers.Add("PRIVATE-TOKEN", token);
                break;
            default: // gitea, gogs
                request.Headers.Add("Authorization", $"token {token}");
                break;
        }
    }

    private string GetUserEndpoint() => _apiStyle switch
    {
        "gitlab" => "/api/v4/user",
        "github" => "/user",
        _ => "/api/v1/user"
    };

    private string GetRepoEndpoint(string owner, string name) => _apiStyle switch
    {
        "gitlab" => $"/api/v4/projects/{Uri.EscapeDataString($"{owner}/{name}")}",
        "github" => $"/repos/{owner}/{name}",
        _ => $"/api/v1/repos/{owner}/{name}"
    };

    private string GetListReposEndpoint(string owner) => _apiStyle switch
    {
        "gitlab" => $"/api/v4/groups/{Uri.EscapeDataString(owner)}/projects?per_page=100",
        "github" => $"/users/{owner}/repos?per_page=100",
        _ => $"/api/v1/users/{owner}/repos?limit=100"
    };

    private string GetCreateRepoEndpoint() => _apiStyle switch
    {
        "gitlab" => "/api/v4/projects",
        "github" => "/user/repos",
        _ => "/api/v1/user/repos"
    };

    private object BuildCreateRepoRequest(string name, string? description, bool isPrivate) => _apiStyle switch
    {
        "gitlab" => new
        {
            name,
            description = description ?? string.Empty,
            visibility = isPrivate ? "private" : "public"
        },
        _ => new
        {
            name,
            description = description ?? string.Empty,
            @private = isPrivate
        }
    };

    private RepositoryInfo? ParseRepositoryInfo(string json, string? owner)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var name = GetJsonString(root, "name") ?? "unknown";
            var fullName = GetJsonString(root, "full_name", "path_with_namespace") ?? $"{owner}/{name}";
            var description = GetJsonString(root, "description");
            var isPrivate = GetJsonBool(root, "private", "visibility");
            var cloneUrl = GetJsonString(root, "clone_url", "http_url_to_repo") ?? string.Empty;
            var sshUrl = GetJsonString(root, "ssh_url", "ssh_url_to_repo");
            var defaultBranch = GetJsonString(root, "default_branch") ?? "main";

            return CreateRepositoryInfo(
                name: name,
                fullName: fullName,
                cloneUrl: cloneUrl,
                sshUrl: sshUrl,
                description: description,
                isPrivate: isPrivate,
                isFork: GetJsonBool(root, "fork", "forked_from_project"),
                defaultBranch: defaultBranch,
                sizeBytes: GetJsonLong(root, "size") * 1024,
                createdAt: GetJsonDateTime(root, "created_at"),
                updatedAt: GetJsonDateTime(root, "updated_at", "last_activity_at"),
                owner: owner);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to parse repository info from JSON");
            return null;
        }
    }

    private IReadOnlyList<RepositoryInfo> ParseRepositoryList(string json, string? owner)
    {
        var repos = new List<RepositoryInfo>();

        try
        {
            using var doc = JsonDocument.Parse(json);

            JsonElement array;
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                array = doc.RootElement;
            }
            else if (doc.RootElement.TryGetProperty("values", out var values))
            {
                array = values;
            }
            else
            {
                return repos;
            }

            foreach (var element in array.EnumerateArray())
            {
                var repo = ParseRepositoryInfo(element.GetRawText(), owner);
                if (repo is not null)
                {
                    repos.Add(repo);
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to parse repository list from JSON");
        }

        return repos;
    }

    private static string? GetJsonString(JsonElement element, params string[] propertyNames)
    {
        foreach (var name in propertyNames)
        {
            if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
        }
        return null;
    }

    private static bool GetJsonBool(JsonElement element, params string[] propertyNames)
    {
        foreach (var name in propertyNames)
        {
            if (element.TryGetProperty(name, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.True) return true;
                if (prop.ValueKind == JsonValueKind.False) return false;
                if (prop.ValueKind == JsonValueKind.String)
                {
                    var str = prop.GetString();
                    return str == "private" || str == "true";
                }
                if (prop.ValueKind == JsonValueKind.Object) return true;
            }
        }
        return false;
    }

    private static long GetJsonLong(JsonElement element, params string[] propertyNames)
    {
        foreach (var name in propertyNames)
        {
            if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.Number)
            {
                return prop.GetInt64();
            }
        }
        return 0;
    }

    private static DateTimeOffset? GetJsonDateTime(JsonElement element, params string[] propertyNames)
    {
        foreach (var name in propertyNames)
        {
            if (element.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                if (DateTimeOffset.TryParse(prop.GetString(), out var dt))
                {
                    return dt;
                }
            }
        }
        return null;
    }
}
