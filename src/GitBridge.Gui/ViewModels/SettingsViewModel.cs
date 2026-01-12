using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly IAppSettingsRepository _settingsRepository;
    private readonly ILoggingService _loggingService;
    private readonly IAppPathService _appPathService;
    private readonly IAutoStartService _autoStartService;
    private readonly ISystemInfoService _systemInfoService;
    private readonly ILogger<SettingsViewModel> _logger;

    #region Theme Properties

    [ObservableProperty]
    private bool _isSystemTheme = true;

    [ObservableProperty]
    private bool _isLightTheme;

    [ObservableProperty]
    private bool _isDarkTheme;

    #endregion

    #region Migration Options

    [ObservableProperty]
    private bool _confirmBeforeMigration = true;

    [ObservableProperty]
    private bool _showDetailedGitOutput;

    [ObservableProperty]
    private bool _autoCleanupTempDirectories = true;

    [ObservableProperty]
    private bool _autoSkipNonGitProjects;

    [ObservableProperty]
    private bool _showNonGitProjectWarnings = true;

    [ObservableProperty]
    private bool _defaultUseMirrorMode;

    [ObservableProperty]
    private bool _defaultCreateIfNotExists = true;

    [ObservableProperty]
    private bool _defaultCreateAsPrivate = true;

    #endregion

    #region Concurrency & History

    [ObservableProperty]
    private int _maxConcurrentMigrations = 3;

    [ObservableProperty]
    private int _maxHistoryEntries = 1000;

    #endregion

    #region Logging Settings

    [ObservableProperty]
    private AppLogLevel _logLevel = AppLogLevel.Information;

    [ObservableProperty]
    private bool _enableFileLogging = true;

    [ObservableProperty]
    private bool _enableConsoleLogging = true;

    [ObservableProperty]
    private int _maxLogFileSizeMb = 10;

    [ObservableProperty]
    private int _logRetentionDays = 30;

    [ObservableProperty]
    private string _logDirectory = string.Empty;

    [ObservableProperty]
    private string _logFilesSize = "Calculating...";

    #endregion

    #region Directory Settings

    [ObservableProperty]
    private string _cacheDirectory = string.Empty;

    [ObservableProperty]
    private string _tempDirectory = string.Empty;

    [ObservableProperty]
    private string _dataDirectory = string.Empty;

    [ObservableProperty]
    private string _cacheSize = "Calculating...";

    [ObservableProperty]
    private string _tempSize = "Calculating...";

    #endregion

    #region System Tray Settings

    [ObservableProperty]
    private bool _enableTrayIcon;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _closeToTray;

    [ObservableProperty]
    private bool _showTrayNotifications = true;

    #endregion

    #region Auto-Start Settings

    [ObservableProperty]
    private bool _enableAutoStart;

    [ObservableProperty]
    private bool _startMinimized;

    [ObservableProperty]
    private bool _isAutoStartSupported;

    #endregion

    #region Update Settings

    [ObservableProperty]
    private bool _checkForUpdatesAutomatically = true;

    [ObservableProperty]
    private bool _checkForPreReleaseUpdates;

    #endregion

    #region Messages

    [ObservableProperty]
    private string? _successMessage;

    [ObservableProperty]
    private string? _errorMessage;

    #endregion

    #region System Info

    [ObservableProperty]
    private string _appVersion = string.Empty;

    [ObservableProperty]
    private string _osInfo = string.Empty;

    [ObservableProperty]
    private string _gitVersion = string.Empty;

    #endregion

    public int[] ConcurrencyOptions { get; } = [1, 2, 3, 5, 10];
    public int[] HistoryLimitOptions { get; } = [100, 500, 1000, 5000, 10000];
    public int[] LogFileSizeOptions { get; } = [5, 10, 25, 50, 100];
    public int[] LogRetentionOptions { get; } = [7, 14, 30, 60, 90];
    public AppLogLevel[] LogLevelOptions { get; } = [
        AppLogLevel.Trace,
        AppLogLevel.Debug,
        AppLogLevel.Information,
        AppLogLevel.Warning,
        AppLogLevel.Error,
        AppLogLevel.Critical
    ];
    public ProviderType[] AvailableProviders { get; } =
    [
        ProviderType.GitHub,
        ProviderType.GitLab,
        ProviderType.Bitbucket,
        ProviderType.Codeberg,
        ProviderType.Local,
        ProviderType.Custom
    ];

    public SettingsViewModel(
        IAppSettingsRepository settingsRepository,
        ILoggingService loggingService,
        IAppPathService appPathService,
        IAutoStartService autoStartService,
        ISystemInfoService systemInfoService,
        ILogger<SettingsViewModel> logger)
    {
        _settingsRepository = settingsRepository;
        _loggingService = loggingService;
        _appPathService = appPathService;
        _autoStartService = autoStartService;
        _systemInfoService = systemInfoService;
        _logger = logger;

        IsAutoStartSupported = _autoStartService.IsSupported;

        _ = LoadSettingsAsync();
        _ = LoadSystemInfoAsync();
    }


    private async Task LoadSettingsAsync()
    {
        try
        {
            var settings = await _settingsRepository.GetAsync();

            if (settings is not null)
            {
                // Appearance - Theme
                switch (settings.Theme)
                {
                    case "Light":
                        IsLightTheme = true;
                        IsSystemTheme = false;
                        IsDarkTheme = false;
                        break;
                    case "Dark":
                        IsDarkTheme = true;
                        IsSystemTheme = false;
                        IsLightTheme = false;
                        break;
                    default: // "System" or null
                        IsSystemTheme = true;
                        IsLightTheme = false;
                        IsDarkTheme = false;
                        break;
                }

                // Migration Options
                ConfirmBeforeMigration = settings.ConfirmBeforeMigration;
                ShowDetailedGitOutput = settings.ShowDetailedGitOutput;
                AutoCleanupTempDirectories = settings.AutoCleanupTempDirectories;
                AutoSkipNonGitProjects = settings.AutoSkipNonGitProjects;
                ShowNonGitProjectWarnings = settings.ShowNonGitProjectWarnings;

                // Concurrency & History
                MaxConcurrentMigrations = settings.MaxConcurrentMigrations;
                MaxHistoryEntries = settings.MaxHistoryEntries;

                // Logging
                LogLevel = settings.LogLevel;
                EnableFileLogging = settings.EnableFileLogging;
                EnableConsoleLogging = settings.EnableConsoleLogging;
                MaxLogFileSizeMb = settings.MaxLogFileSizeMb;
                LogRetentionDays = settings.LogRetentionDays;

                // System Tray
                EnableTrayIcon = settings.EnableTrayIcon;
                MinimizeToTray = settings.MinimizeToTray;
                CloseToTray = settings.CloseToTray;
                ShowTrayNotifications = settings.ShowTrayNotifications;

                // Auto-Start
                EnableAutoStart = settings.EnableAutoStart;
                StartMinimized = settings.StartMinimized;

                // Updates
                CheckForUpdatesAutomatically = settings.CheckForUpdatesAutomatically;
                CheckForPreReleaseUpdates = settings.CheckForPreReleaseUpdates;
            }

            // Load directory paths
            LogDirectory = settings?.DefaultLogDirectory ?? _appPathService.LogDirectory;
            CacheDirectory = settings?.DefaultCacheDirectory ?? _appPathService.CacheDirectory;
            TempDirectory = settings?.DefaultTempDirectory ?? _appPathService.TempDirectory;
            DataDirectory = settings?.DefaultDataDirectory ?? _appPathService.AppDataDirectory;

            // Apply theme
            ApplyTheme();

            // Calculate sizes
            await CalculateDirectorySizesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load settings");
            ErrorMessage = "Failed to load settings";
        }
    }

    private async Task LoadSystemInfoAsync()
    {
        try
        {
            AppVersion = _systemInfoService.AppVersion;
            OsInfo = $"{_systemInfoService.OsName} {_systemInfoService.OsVersion} ({_systemInfoService.OsArchitecture})";
            GitVersion = await _systemInfoService.GetGitVersionAsync() ?? "Not installed";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load system info");
        }
    }

    private async Task CalculateDirectorySizesAsync()
    {
        await Task.Run(() =>
        {
            try
            {
                var logSize = _appPathService.GetDirectorySize(_appPathService.LogDirectory);
                LogFilesSize = FormatBytes(logSize);

                var cacheSize = _appPathService.GetDirectorySize(_appPathService.CacheDirectory);
                CacheSize = FormatBytes(cacheSize);

                var tempSize = _appPathService.GetDirectorySize(_appPathService.TempDirectory);
                TempSize = FormatBytes(tempSize);
            }
            catch
            {
                LogFilesSize = "Unknown";
                CacheSize = "Unknown";
                TempSize = "Unknown";
            }
        });
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    partial void OnIsSystemThemeChanged(bool value)
    {
        if (value)
        {
            IsLightTheme = false;
            IsDarkTheme = false;
            ApplyTheme();
        }
    }

    partial void OnIsLightThemeChanged(bool value)
    {
        if (value)
        {
            IsSystemTheme = false;
            IsDarkTheme = false;
            ApplyTheme();
        }
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        if (value)
        {
            IsSystemTheme = false;
            IsLightTheme = false;
            ApplyTheme();
        }
    }

    partial void OnLogLevelChanged(AppLogLevel value)
    {
        _loggingService.SetLogLevel(value);
    }

    partial void OnEnableFileLoggingChanged(bool value)
    {
        _loggingService.SetFileLoggingEnabled(value);
    }

    private void ApplyTheme()
    {
        if (Application.Current is null)
            return;

        if (IsSystemTheme)
        {
            Application.Current.RequestedThemeVariant = ThemeVariant.Default;
        }
        else if (IsDarkTheme)
        {
            Application.Current.RequestedThemeVariant = ThemeVariant.Dark;
        }
        else
        {
            Application.Current.RequestedThemeVariant = ThemeVariant.Light;
        }
    }

    private string GetCurrentTheme()
    {
        if (IsSystemTheme)
            return "System";
        if (IsDarkTheme)
            return "Dark";
        return "Light";
    }

    [RelayCommand]
    private async Task SaveSettingsAsync()
    {
        ClearMessages();

        try
        {
            var settings = await _settingsRepository.GetAsync() ?? new AppSettings();

            // Appearance
            settings.Theme = GetCurrentTheme();

            // Migration Options
            settings.ConfirmBeforeMigration = ConfirmBeforeMigration;
            settings.ShowDetailedGitOutput = ShowDetailedGitOutput;
            settings.AutoCleanupTempDirectories = AutoCleanupTempDirectories;
            settings.AutoSkipNonGitProjects = AutoSkipNonGitProjects;
            settings.ShowNonGitProjectWarnings = ShowNonGitProjectWarnings;

            // Concurrency & History
            settings.MaxConcurrentMigrations = MaxConcurrentMigrations;
            settings.MaxHistoryEntries = MaxHistoryEntries;

            // Logging
            settings.LogLevel = LogLevel;
            settings.EnableFileLogging = EnableFileLogging;
            settings.EnableConsoleLogging = EnableConsoleLogging;
            settings.MaxLogFileSizeMb = MaxLogFileSizeMb;
            settings.LogRetentionDays = LogRetentionDays;
            settings.DefaultLogDirectory = LogDirectory;

            // Directories
            settings.DefaultCacheDirectory = CacheDirectory;
            settings.DefaultTempDirectory = TempDirectory;
            settings.DefaultDataDirectory = DataDirectory;

            // System Tray
            settings.EnableTrayIcon = EnableTrayIcon;
            settings.MinimizeToTray = MinimizeToTray;
            settings.CloseToTray = CloseToTray;
            settings.ShowTrayNotifications = ShowTrayNotifications;

            // Auto-Start
            settings.EnableAutoStart = EnableAutoStart;
            settings.StartMinimized = StartMinimized;

            // Updates
            settings.CheckForUpdatesAutomatically = CheckForUpdatesAutomatically;
            settings.CheckForPreReleaseUpdates = CheckForPreReleaseUpdates;

            settings.ModifiedAt = DateTimeOffset.UtcNow;

            await _settingsRepository.SaveAsync(settings);

            // Apply auto-start setting
            if (EnableAutoStart)
            {
                await _autoStartService.EnableAsync(StartMinimized);
            }
            else
            {
                await _autoStartService.DisableAsync();
            }

            SuccessMessage = "Settings saved successfully";
            _logger.LogInformation("Settings saved");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save settings");
            ErrorMessage = $"Failed to save settings: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ResetToDefaultsAsync()
    {
        ClearMessages();

        // Appearance - System theme is default
        IsSystemTheme = true;
        IsLightTheme = false;
        IsDarkTheme = false;

        // Migration Options
        ConfirmBeforeMigration = true;
        ShowDetailedGitOutput = false;
        AutoCleanupTempDirectories = true;
        AutoSkipNonGitProjects = false;
        ShowNonGitProjectWarnings = true;

        // Concurrency & History
        MaxConcurrentMigrations = 3;
        MaxHistoryEntries = 1000;

        // Logging
        LogLevel = AppLogLevel.Information;
        EnableFileLogging = true;
        EnableConsoleLogging = true;
        MaxLogFileSizeMb = 10;
        LogRetentionDays = 30;

        // Reset directories to default
        _appPathService.ResetToDefaults();
        LogDirectory = _appPathService.LogDirectory;
        CacheDirectory = _appPathService.CacheDirectory;
        TempDirectory = _appPathService.TempDirectory;
        DataDirectory = _appPathService.AppDataDirectory;

        // System Tray
        EnableTrayIcon = false;
        MinimizeToTray = false;
        CloseToTray = false;
        ShowTrayNotifications = true;

        // Auto-Start
        EnableAutoStart = false;
        StartMinimized = false;

        // Updates
        CheckForUpdatesAutomatically = true;
        CheckForPreReleaseUpdates = false;

        await SaveSettingsAsync();
        SuccessMessage = "Settings reset to defaults";
    }

    [RelayCommand]
    private async Task ClearCacheAsync()
    {
        ClearMessages();
        try
        {
            var count = _appPathService.ClearCache();
            SuccessMessage = $"Cleared {count} items from cache";
            await CalculateDirectorySizesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to clear cache: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ClearTempAsync()
    {
        ClearMessages();
        try
        {
            var count = _appPathService.ClearTemp();
            SuccessMessage = $"Cleared {count} items from temp directory";
            await CalculateDirectorySizesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to clear temp: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ClearOldLogsAsync()
    {
        ClearMessages();
        try
        {
            var count = _loggingService.ClearOldLogs(LogRetentionDays);
            SuccessMessage = $"Cleared {count} old log files";
            await CalculateDirectorySizesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to clear logs: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenLogDirectory()
    {
        try
        {
            var path = _appPathService.LogDirectory;
            if (Directory.Exists(path))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to open log directory: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task GenerateConfigFileAsync()
    {
        ClearMessages();
        try
        {
            var configPath = _appPathService.ConfigFilePath;
            await _systemInfoService.GenerateConfigFileAsync(configPath);
            SuccessMessage = $"Config file generated at {configPath}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to generate config file: {ex.Message}";
        }
    }

    private void ClearMessages()
    {
        SuccessMessage = null;
        ErrorMessage = null;
    }
}
