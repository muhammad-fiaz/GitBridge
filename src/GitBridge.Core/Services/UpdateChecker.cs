using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GitBridge.Core.Data.Repositories;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for checking application updates from GitHub releases.
/// </summary>
public interface IUpdateChecker
{
    Task<UpdateInfo?> CheckForUpdatesAsync(CancellationToken cancellationToken = default);
    Task<bool> IsUpdateAvailableAsync(CancellationToken cancellationToken = default);
}

public class UpdateInfo
{
    public string CurrentVersion { get; set; } = string.Empty;
    public string LatestVersion { get; set; } = string.Empty;
    public string ReleaseUrl { get; set; } = string.Empty;
    public string ReleaseNotes { get; set; } = string.Empty;
    public DateTimeOffset PublishedAt { get; set; }
    public bool IsUpdateAvailable { get; set; }
    public string DownloadUrl { get; set; } = string.Empty;
}

public class UpdateChecker : IUpdateChecker
{
    private const string GitHubApiUrl = "https://api.github.com/repos/muhammad-fiaz/gitbridge/releases/latest";
    private const string CurrentVersion = "0.0.1";

    private readonly HttpClient _httpClient;
    private readonly IAppSettingsRepository _settingsRepository;
    private readonly ILogger<UpdateChecker> _logger;

    public UpdateChecker(
        HttpClient httpClient,
        IAppSettingsRepository settingsRepository,
        ILogger<UpdateChecker> logger)
    {
        _httpClient = httpClient;
        _settingsRepository = settingsRepository;
        _logger = logger;

        _httpClient.DefaultRequestHeaders.Add("User-Agent", "GitBridge");
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/vnd.github.v3+json");
    }

    public async Task<UpdateInfo?> CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync(GitHubApiUrl, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Failed to check for updates: {StatusCode}", response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var release = JsonSerializer.Deserialize<GitHubRelease>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (release is null)
            {
                return null;
            }

            var latestVersion = release.TagName?.TrimStart('v') ?? "0.0.0";
            var isUpdateAvailable = CompareVersions(CurrentVersion, latestVersion) < 0;

            return new UpdateInfo
            {
                CurrentVersion = CurrentVersion,
                LatestVersion = latestVersion,
                ReleaseUrl = release.HtmlUrl ?? string.Empty,
                ReleaseNotes = release.Body ?? string.Empty,
                PublishedAt = release.PublishedAt,
                IsUpdateAvailable = isUpdateAvailable,
                DownloadUrl = release.HtmlUrl ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for updates");
            return null;
        }
    }

    public async Task<bool> IsUpdateAvailableAsync(CancellationToken cancellationToken = default)
    {
        var updateInfo = await CheckForUpdatesAsync(cancellationToken);
        return updateInfo?.IsUpdateAvailable ?? false;
    }

    private static int CompareVersions(string current, string latest)
    {
        var currentParts = current.Split('.');
        var latestParts = latest.Split('.');

        for (int i = 0; i < Math.Max(currentParts.Length, latestParts.Length); i++)
        {
            var currentPart = i < currentParts.Length && int.TryParse(currentParts[i], out var c) ? c : 0;
            var latestPart = i < latestParts.Length && int.TryParse(latestParts[i], out var l) ? l : 0;

            if (currentPart < latestPart) return -1;
            if (currentPart > latestPart) return 1;
        }

        return 0;
    }

    private class GitHubRelease
    {
        public string? TagName { get; set; }
        public string? HtmlUrl { get; set; }
        public string? Body { get; set; }
        public DateTimeOffset PublishedAt { get; set; }
    }
}
