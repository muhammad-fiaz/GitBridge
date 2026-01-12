using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Services;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class AboutViewModel : ViewModelBase
{
    private readonly IUpdateChecker _updateChecker;
    private readonly IGitEngine _gitEngine;
    private readonly IAppPathService _appPathService;
    private readonly IMigrationHistoryRepository _migrationHistoryRepository;
    private readonly IProviderConfigRepository _providerConfigRepository;
    private readonly ILogger<AboutViewModel> _logger;

    [ObservableProperty]
    private string _version = "0.0.1";

    [ObservableProperty]
    private string _buildInfo = string.Empty;

    [ObservableProperty]
    private string _copyright = "Copyright (c) Muhammad Fiaz 2026";

    [ObservableProperty]
    private string _license = "GNU General Public License v3.0";

    [ObservableProperty]
    private string _dotNetVersion = string.Empty;

    [ObservableProperty]
    private string _osInfo = string.Empty;

    [ObservableProperty]
    private string _gitVersion = "Checking...";

    [ObservableProperty]
    private string _gitPath = "Checking...";

    [ObservableProperty]
    private string _databaseInfo = string.Empty;

    [ObservableProperty]
    private string _dataDirectory = string.Empty;

    [ObservableProperty]
    private string _machineName = string.Empty;

    [ObservableProperty]
    private int _totalMigrations;

    [ObservableProperty]
    private int _successfulMigrations;

    [ObservableProperty]
    private int _configuredProviders;

    [ObservableProperty]
    private bool _isCheckingUpdate;

    [ObservableProperty]
    private string? _updateMessage;

    [ObservableProperty]
    private bool _isUpdateAvailable;

    [ObservableProperty]
    private string _latestVersion = string.Empty;

    [ObservableProperty]
    private string _releaseUrl = string.Empty;

    public AboutViewModel(
        IUpdateChecker updateChecker,
        IGitEngine gitEngine,
        IAppPathService appPathService,
        IMigrationHistoryRepository migrationHistoryRepository,
        IProviderConfigRepository providerConfigRepository,
        ILogger<AboutViewModel> logger)
    {
        _updateChecker = updateChecker;
        _gitEngine = gitEngine;
        _appPathService = appPathService;
        _migrationHistoryRepository = migrationHistoryRepository;
        _providerConfigRepository = providerConfigRepository;
        _logger = logger;

        LoadSystemInfo();
        _ = LoadAsyncInfoAsync();
    }

    private void LoadSystemInfo()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;
        Version = version?.ToString(3) ?? "0.0.1";

        var buildDate = GetBuildDate(assembly);
        BuildInfo = buildDate.HasValue
            ? $"Built on {buildDate.Value:yyyy-MM-dd}"
            : "Development build";

        DotNetVersion = $".NET {Environment.Version}";
        OsInfo = $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";
        MachineName = Environment.MachineName;
        DataDirectory = _appPathService.AppDataDirectory;
        DatabaseInfo = "SQLite (Local)";
    }

    private async Task LoadAsyncInfoAsync()
    {
        try
        {
            // Load Git info
            if (await _gitEngine.IsGitAvailableAsync())
            {
                GitVersion = await _gitEngine.GetGitVersionAsync();
                GitPath = await _gitEngine.GetGitPathAsync();
            }
            else
            {
                GitVersion = "Not installed";
                GitPath = "N/A";
            }

            // Load statistics
            var history = await _migrationHistoryRepository.GetAllAsync();
            TotalMigrations = history.Count;
            SuccessfulMigrations = history.Count(h => h.Status == Core.Enums.MigrationStatus.Success);

            var providers = await _providerConfigRepository.GetAllAsync();
            ConfiguredProviders = providers.Count;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load async info in AboutViewModel");
        }
    }

    private static DateTime? GetBuildDate(Assembly assembly)
    {
        try
        {
            var attr = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attr?.InformationalVersion != null)
            {
                var version = attr.InformationalVersion;
                var plusIndex = version.IndexOf('+');
                if (plusIndex > 0 && version.Length > plusIndex + 8)
                {
                    // Try to parse the commit hash date
                    return null;
                }
            }

            // Fallback to app directory file date
            var baseDir = AppContext.BaseDirectory;
            if (!string.IsNullOrEmpty(baseDir))
            {
                var exePath = System.IO.Path.Combine(baseDir, "GitBridge.Gui.dll");
                if (System.IO.File.Exists(exePath))
                {
                    return System.IO.File.GetLastWriteTime(exePath);
                }
            }
        }
        catch
        {
            // Ignore
        }
        return null;
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        IsCheckingUpdate = true;
        UpdateMessage = null;
        IsUpdateAvailable = false;

        try
        {
            var updateInfo = await _updateChecker.CheckForUpdatesAsync();

            if (updateInfo is null)
            {
                UpdateMessage = "Unable to check for updates. Please try again later.";
                return;
            }

            if (updateInfo.IsUpdateAvailable)
            {
                IsUpdateAvailable = true;
                LatestVersion = updateInfo.LatestVersion;
                ReleaseUrl = updateInfo.ReleaseUrl;
                UpdateMessage = $"New version {updateInfo.LatestVersion} is available!";
            }
            else
            {
                UpdateMessage = "You are running the latest version.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check for updates");
            UpdateMessage = "Failed to check for updates.";
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    [RelayCommand]
    private void OpenWebsite()
    {
        OpenUrl("https://muhammad-fiaz.github.io");
    }

    [RelayCommand]
    private void OpenRepository()
    {
        OpenUrl("https://github.com/muhammad-fiaz/gitbridge");
    }

    [RelayCommand]
    private void OpenLicense()
    {
        OpenUrl("https://github.com/muhammad-fiaz/gitbridge/blob/main/LICENSE");
    }

    [RelayCommand]
    private void OpenDocumentation()
    {
        OpenUrl("https://github.com/muhammad-fiaz/gitbridge/wiki");
    }

    [RelayCommand]
    private void OpenChangelog()
    {
        OpenUrl("https://github.com/muhammad-fiaz/gitbridge/blob/main/CHANGELOG.md");
    }

    [RelayCommand]
    private void OpenGitHubSponsors()
    {
        OpenUrl("https://github.com/sponsors/muhammad-fiaz");
    }

    [RelayCommand]
    private void OpenKoFi()
    {
        OpenUrl("https://ko-fi.com/muhammadfiaz");
    }

    [RelayCommand]
    private void OpenCustomDonation()
    {
        OpenUrl("https://pay.muhammadfiaz.com");
    }

    [RelayCommand]
    private void OpenLatestRelease()
    {
        if (!string.IsNullOrEmpty(ReleaseUrl))
        {
            OpenUrl(ReleaseUrl);
        }
        else
        {
            OpenUrl("https://github.com/muhammad-fiaz/gitbridge/releases/latest");
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {
            // Fallback for different platforms
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Process.Start(new ProcessStartInfo("cmd", $"/c start {url}") { CreateNoWindow = true });
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                Process.Start("xdg-open", url);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                Process.Start("open", url);
            }
        }
    }
}
