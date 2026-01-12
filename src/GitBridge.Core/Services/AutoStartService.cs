using GitBridge.Core.Abstractions;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for managing application auto-start functionality.
/// </summary>
public class AutoStartService : IAutoStartService
{
    private const string AppName = "GitBridge";
    private const string AppIdentifier = "dev.fiaz.gitbridge";
    private readonly ILogger<AutoStartService> _logger;
    private readonly string _executablePath;
    private bool _wasAutoStarted;

    public AutoStartService(ILogger<AutoStartService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _executablePath = Environment.ProcessPath ?? "";

        // Check command line args for auto-start flag
        var args = Environment.GetCommandLineArgs();
        _wasAutoStarted = args.Contains("--autostart") || args.Contains("/autostart");
    }

    /// <inheritdoc />
    public bool IsEnabled => CheckAutoStartEnabled();

    /// <inheritdoc />
    public bool IsSupported =>
        OperatingSystem.IsWindows() ||
        OperatingSystem.IsLinux() ||
        OperatingSystem.IsMacOS();

    /// <inheritdoc />
    public bool WasAutoStarted => _wasAutoStarted;

    /// <inheritdoc />
    public async Task<bool> EnableAsync(bool startMinimized = false)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return await EnableWindowsAutoStartAsync(startMinimized);
            }
            if (OperatingSystem.IsLinux())
            {
                return await EnableLinuxAutoStartAsync(startMinimized);
            }
            if (OperatingSystem.IsMacOS())
            {
                return await EnableMacOsAutoStartAsync(startMinimized);
            }

            _logger.LogWarning("Auto-start not supported on this platform");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enable auto-start");
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DisableAsync()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return await DisableWindowsAutoStartAsync();
            }
            if (OperatingSystem.IsLinux())
            {
                return await DisableLinuxAutoStartAsync();
            }
            if (OperatingSystem.IsMacOS())
            {
                return await DisableMacOsAutoStartAsync();
            }

            _logger.LogWarning("Auto-start not supported on this platform");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disable auto-start");
            return false;
        }
    }

    private bool CheckAutoStartEnabled()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return CheckWindowsAutoStart();
            }
            if (OperatingSystem.IsLinux())
            {
                return CheckLinuxAutoStart();
            }
            if (OperatingSystem.IsMacOS())
            {
                return CheckMacOsAutoStart();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check auto-start status");
        }
        return false;
    }

    #region Windows Auto-Start

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private Task<bool> EnableWindowsAutoStartAsync(bool startMinimized)
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

            if (key == null)
            {
                _logger.LogError("Failed to open registry key for auto-start");
                return Task.FromResult(false);
            }

            var args = startMinimized ? " --autostart --minimized" : " --autostart";
            key.SetValue(AppName, $"\"{_executablePath}\"{args}");

            _logger.LogInformation("Auto-start enabled on Windows");
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enable Windows auto-start");
            return Task.FromResult(false);
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private Task<bool> DisableWindowsAutoStartAsync()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);

            if (key == null)
            {
                return Task.FromResult(true);
            }

            key.DeleteValue(AppName, false);
            _logger.LogInformation("Auto-start disabled on Windows");
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disable Windows auto-start");
            return Task.FromResult(false);
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private bool CheckWindowsAutoStart()
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
        return key?.GetValue(AppName) != null;
    }

    #endregion

    #region Linux Auto-Start

    private async Task<bool> EnableLinuxAutoStartAsync(bool startMinimized)
    {
        try
        {
            var autostartDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".config", "autostart");

            if (!Directory.Exists(autostartDir))
            {
                Directory.CreateDirectory(autostartDir);
            }

            var desktopFile = Path.Combine(autostartDir, $"{AppIdentifier}.desktop");
            var args = startMinimized ? " --autostart --minimized" : " --autostart";

            var content = $"""
                [Desktop Entry]
                Type=Application
                Name={AppName}
                Comment=Git Repository Migration Tool
                Exec={_executablePath}{args}
                Terminal=false
                Categories=Development;Utility;
                StartupNotify=false
                X-GNOME-Autostart-enabled=true
                """;

            await File.WriteAllTextAsync(desktopFile, content);
            _logger.LogInformation("Auto-start enabled on Linux");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enable Linux auto-start");
            return false;
        }
    }

    private Task<bool> DisableLinuxAutoStartAsync()
    {
        try
        {
            var desktopFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".config", "autostart", $"{AppIdentifier}.desktop");

            if (File.Exists(desktopFile))
            {
                File.Delete(desktopFile);
            }

            _logger.LogInformation("Auto-start disabled on Linux");
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disable Linux auto-start");
            return Task.FromResult(false);
        }
    }

    private bool CheckLinuxAutoStart()
    {
        var desktopFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".config", "autostart", $"{AppIdentifier}.desktop");
        return File.Exists(desktopFile);
    }

    #endregion

    #region macOS Auto-Start

    private async Task<bool> EnableMacOsAutoStartAsync(bool startMinimized)
    {
        try
        {
            var launchAgentsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "LaunchAgents");

            if (!Directory.Exists(launchAgentsDir))
            {
                Directory.CreateDirectory(launchAgentsDir);
            }

            var plistFile = Path.Combine(launchAgentsDir, $"{AppIdentifier}.plist");
            var args = startMinimized ? "--autostart --minimized" : "--autostart";

            var content = $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0">
                <dict>
                    <key>Label</key>
                    <string>{AppIdentifier}</string>
                    <key>ProgramArguments</key>
                    <array>
                        <string>{_executablePath}</string>
                        <string>{args}</string>
                    </array>
                    <key>RunAtLoad</key>
                    <true/>
                    <key>KeepAlive</key>
                    <false/>
                </dict>
                </plist>
                """;

            await File.WriteAllTextAsync(plistFile, content);
            _logger.LogInformation("Auto-start enabled on macOS");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to enable macOS auto-start");
            return false;
        }
    }

    private Task<bool> DisableMacOsAutoStartAsync()
    {
        try
        {
            var plistFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library", "LaunchAgents", $"{AppIdentifier}.plist");

            if (File.Exists(plistFile))
            {
                File.Delete(plistFile);
            }

            _logger.LogInformation("Auto-start disabled on macOS");
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to disable macOS auto-start");
            return Task.FromResult(false);
        }
    }

    private bool CheckMacOsAutoStart()
    {
        var plistFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library", "LaunchAgents", $"{AppIdentifier}.plist");
        return File.Exists(plistFile);
    }

    #endregion
}
