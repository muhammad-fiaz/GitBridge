using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services.Providers;

/// <summary>
/// Local file system provider for Git repositories.
/// </summary>
public sealed class LocalProvider : BaseGitProvider
{
    public LocalProvider(ILogger<LocalProvider> logger, IHttpClientFactory httpClientFactory)
        : base(logger, httpClientFactory)
    {
    }

    public override ProviderType ProviderType => ProviderType.Local;

    public override ProviderCapabilities Capabilities { get; protected set; } = ProviderCapabilities.CreateDefault(ProviderType.Local);

    private string GetBasePath() => _config.BaseUrl ?? Environment.CurrentDirectory;

    public override Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default)
    {
        // Local provider doesn't need authentication
        var basePath = GetBasePath();
        var isValid = Directory.Exists(basePath);
        Logger.LogInformation("Local provider validation: {IsValid} (path exists: {Path})", isValid, basePath);
        return Task.FromResult(isValid);
    }

    public override Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var basePath = GetBasePath();
        var repoPath = Path.Combine(basePath, owner, name);

        if (!Directory.Exists(repoPath))
        {
            // Try without owner
            repoPath = Path.Combine(basePath, name);
        }

        if (!Directory.Exists(repoPath))
        {
            Logger.LogDebug("Local repository not found: {Path}", repoPath);
            return Task.FromResult<RepositoryInfo?>(null);
        }

        // Check if it's a git repository
        var gitDir = Path.Combine(repoPath, ".git");
        var isGitRepo = Directory.Exists(gitDir) || IsBareRepository(repoPath);

        if (!isGitRepo)
        {
            Logger.LogDebug("Path exists but is not a git repository: {Path}", repoPath);
            return Task.FromResult<RepositoryInfo?>(null);
        }

        return Task.FromResult<RepositoryInfo?>(CreateLocalRepositoryInfo(repoPath, name, owner));
    }

    public override Task<IReadOnlyList<RepositoryInfo>> ListRepositoriesAsync(string owner, string? token, CancellationToken cancellationToken = default)
    {
        var basePath = GetBasePath();
        var searchPath = string.IsNullOrEmpty(owner)
            ? basePath
            : Path.Combine(basePath, owner);

        if (!Directory.Exists(searchPath))
        {
            return Task.FromResult<IReadOnlyList<RepositoryInfo>>([]);
        }

        var repos = new List<RepositoryInfo>();
        var directories = Directory.GetDirectories(searchPath);

        foreach (var dir in directories)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var gitDir = Path.Combine(dir, ".git");
            if (Directory.Exists(gitDir) || IsBareRepository(dir))
            {
                var name = Path.GetFileName(dir);
                repos.Add(CreateLocalRepositoryInfo(dir, name, owner));
            }
        }

        return Task.FromResult<IReadOnlyList<RepositoryInfo>>(repos);
    }

    public override Task<RepositoryInfo> CreateRepositoryAsync(string owner, string name, string? description, bool isPrivate, string? token, CancellationToken cancellationToken = default)
    {
        var basePath = GetBasePath();
        var repoPath = string.IsNullOrEmpty(owner)
            ? Path.Combine(basePath, name)
            : Path.Combine(basePath, owner, name);

        if (Directory.Exists(repoPath))
        {
            throw new InvalidOperationException($"Directory already exists: {repoPath}");
        }

        Directory.CreateDirectory(repoPath);
        Logger.LogInformation("Created local repository directory: {Path}", repoPath);

        return Task.FromResult(CreateLocalRepositoryInfo(repoPath, name, owner));
    }

    public override async Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default)
    {
        var repo = await GetRepositoryAsync(owner, name, token, cancellationToken);
        return repo is not null;
    }

    public override string GetAuthenticatedCloneUrl(RepositoryInfo repository, string? token)
    {
        // Local paths don't need authentication
        return repository.CloneUrl ?? string.Empty;
    }

    private static bool IsBareRepository(string path)
    {
        // A bare repository has HEAD, objects/, and refs/ directly in the directory
        return File.Exists(Path.Combine(path, "HEAD")) &&
               Directory.Exists(Path.Combine(path, "objects")) &&
               Directory.Exists(Path.Combine(path, "refs"));
    }

    private RepositoryInfo CreateLocalRepositoryInfo(string path, string name, string? owner)
    {
        var dirInfo = new DirectoryInfo(path);
        var sizeBytes = GetDirectorySize(dirInfo);

        return CreateRepositoryInfo(
            name: name,
            fullName: string.IsNullOrEmpty(owner) ? name : $"{owner}/{name}",
            cloneUrl: path,
            sshUrl: null,
            description: null,
            isPrivate: true,
            isFork: false,
            defaultBranch: "main",
            sizeBytes: sizeBytes,
            createdAt: dirInfo.CreationTimeUtc,
            updatedAt: dirInfo.LastWriteTimeUtc,
            owner: owner);
    }

    private static long GetDirectorySize(DirectoryInfo dir)
    {
        try
        {
            return dir.EnumerateFiles("*", SearchOption.AllDirectories)
                      .Sum(file => file.Length);
        }
        catch
        {
            return 0;
        }
    }
}
