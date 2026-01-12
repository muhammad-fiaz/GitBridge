using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IUpdateChecker _updateChecker;
    private readonly IAppSettingsRepository _settingsRepository;
    private readonly ILogger<MainWindowViewModel> _logger;

    [ObservableProperty]
    private ViewModelBase _currentView;

    [ObservableProperty]
    private int _selectedNavigationIndex;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isUpdateAvailable;

    [ObservableProperty]
    private string _updateVersion = string.Empty;

    public MainWindowViewModel(
        IServiceProvider serviceProvider,
        IUpdateChecker updateChecker,
        IAppSettingsRepository settingsRepository,
        ILogger<MainWindowViewModel> logger)
    {
        _serviceProvider = serviceProvider;
        _updateChecker = updateChecker;
        _settingsRepository = settingsRepository;
        _logger = logger;
        _currentView = _serviceProvider.GetRequiredService<MigrationViewModel>();

        _ = CheckForUpdatesOnStartupAsync();
        _ = LoadThemeAsync();
    }

    private async Task LoadThemeAsync()
    {
        try
        {
            var settings = await _settingsRepository.GetAsync();
            if (Application.Current is not null && settings?.Theme is not null)
            {
                Application.Current.RequestedThemeVariant = settings.Theme switch
                {
                    "Light" => Avalonia.Styling.ThemeVariant.Light,
                    "Dark" => Avalonia.Styling.ThemeVariant.Dark,
                    _ => Avalonia.Styling.ThemeVariant.Default // System theme
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load theme preference");
        }
    }

    private async Task CheckForUpdatesOnStartupAsync()
    {
        try
        {
            // Always check for updates on startup
            var updateInfo = await _updateChecker.CheckForUpdatesAsync();
            if (updateInfo?.IsUpdateAvailable == true)
            {
                IsUpdateAvailable = true;
                UpdateVersion = updateInfo.LatestVersion;
                StatusMessage = $"Update available: v{updateInfo.LatestVersion}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check for updates on startup");
        }
    }

    partial void OnSelectedNavigationIndexChanged(int value)
    {
        CurrentView = value switch
        {
            0 => _serviceProvider.GetRequiredService<MigrationViewModel>(),
            1 => _serviceProvider.GetRequiredService<ConfigurationViewModel>(),
            2 => _serviceProvider.GetRequiredService<HistoryViewModel>(),
            3 => _serviceProvider.GetRequiredService<SettingsViewModel>(),
            4 => _serviceProvider.GetRequiredService<AboutViewModel>(),
            _ => _serviceProvider.GetRequiredService<MigrationViewModel>()
        };
    }

    [RelayCommand]
    private void NavigateToMigration()
    {
        SelectedNavigationIndex = 0;
    }

    [RelayCommand]
    private void NavigateToConfiguration()
    {
        SelectedNavigationIndex = 1;
    }

    [RelayCommand]
    private void NavigateToHistory()
    {
        SelectedNavigationIndex = 2;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        SelectedNavigationIndex = 3;
    }

    [RelayCommand]
    private void NavigateToAbout()
    {
        SelectedNavigationIndex = 4;
    }

    [RelayCommand]
    private void OpenUpdatePage()
    {
        OpenUrl("https://github.com/muhammad-fiaz/gitbridge/releases/latest");
    }

    public void UpdateStatus(string message)
    {
        StatusMessage = message;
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
