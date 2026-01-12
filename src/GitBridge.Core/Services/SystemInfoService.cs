using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using GitBridge.Core.Abstractions;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for retrieving system information.
/// </summary>
public class SystemInfoService : ISystemInfoService
{
    private const string AppIdentifier = "dev.fiaz.gitbridge";
    private readonly IAppPathService _appPathService;
    private DateTime? _installDate;

    public SystemInfoService(IAppPathService appPathService)
    {
        _appPathService = appPathService ?? throw new ArgumentNullException(nameof(appPathService));
    }

    /// <inheritdoc />
    public string AppId => AppIdentifier;

    /// <inheritdoc />
    public string AppVersion
    {
        get
        {
            var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            return version?.ToString() ?? "0.0.1";
        }
    }

    /// <inheritdoc />
    public string OsName
    {
        get
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return "Windows";
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                return "macOS";
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                return "Linux";
            return RuntimeInformation.OSDescription;
        }
    }

    /// <inheritdoc />
    public string OsVersion => Environment.OSVersion.Version.ToString();

    /// <inheritdoc />
    public string OsArchitecture => RuntimeInformation.OSArchitecture.ToString();

    /// <inheritdoc />
    public string MachineName
    {
        get
        {
            try
            {
                return Environment.MachineName;
            }
            catch
            {
                return "Unknown";
            }
        }
    }

    /// <inheritdoc />
    public int ProcessorCount => Environment.ProcessorCount;

    /// <inheritdoc />
    public long TotalPhysicalMemory
    {
        get
        {
            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    return GetWindowsMemory();
                }
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    return GetLinuxMemory();
                }
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    return GetMacOsMemory();
                }
            }
            catch
            {
                // Fall through
            }
            return 0;
        }
    }

    /// <inheritdoc />
    public string RuntimeVersion => RuntimeInformation.FrameworkDescription;

    /// <inheritdoc />
    public DateTime InstallDate
    {
        get
        {
            if (_installDate.HasValue)
            {
                return _installDate.Value;
            }

            // Try to get from config file
            var configPath = _appPathService.ConfigFilePath;
            if (File.Exists(configPath))
            {
                try
                {
                    var json = File.ReadAllText(configPath);
                    var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("installDate", out var installDateElement))
                    {
                        _installDate = installDateElement.GetDateTime();
                        return _installDate.Value;
                    }
                }
                catch
                {
                    // Fall through
                }
            }

            // Use database file creation date as fallback
            var dbPath = _appPathService.DatabasePath;
            if (File.Exists(dbPath))
            {
                _installDate = File.GetCreationTime(dbPath);
                return _installDate.Value;
            }

            // First run
            _installDate = DateTime.Now;
            return _installDate.Value;
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetGitVersionAsync()
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode == 0)
            {
                return output.Trim();
            }
        }
        catch
        {
            // Git not installed or not in PATH
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, string>> GetAllSystemInfoAsync()
    {
        var info = new Dictionary<string, string>
        {
            ["appId"] = AppId,
            ["appVersion"] = AppVersion,
            ["osName"] = OsName,
            ["osVersion"] = OsVersion,
            ["osArchitecture"] = OsArchitecture,
            ["machineName"] = MachineName,
            ["processorCount"] = ProcessorCount.ToString(),
            ["totalPhysicalMemory"] = TotalPhysicalMemory.ToString(),
            ["totalPhysicalMemoryFormatted"] = FormatBytes(TotalPhysicalMemory),
            ["runtimeVersion"] = RuntimeVersion,
            ["installDate"] = InstallDate.ToString("o"),
            ["configDirectory"] = _appPathService.ConfigDirectory,
            ["cacheDirectory"] = _appPathService.CacheDirectory,
            ["logDirectory"] = _appPathService.LogDirectory,
            ["tempDirectory"] = _appPathService.TempDirectory,
            ["databasePath"] = _appPathService.DatabasePath
        };

        var gitVersion = await GetGitVersionAsync();
        if (gitVersion != null)
        {
            info["gitVersion"] = gitVersion;
        }

        return info;
    }

    /// <inheritdoc />
    public async Task<bool> GenerateConfigFileAsync(string filePath)
    {
        try
        {
            var systemInfo = await GetAllSystemInfoAsync();

            var config = new
            {
                appId = AppId,
                appVersion = AppVersion,
                installDate = InstallDate,
                lastUpdated = DateTime.Now,
                system = new
                {
                    osName = OsName,
                    osVersion = OsVersion,
                    osArchitecture = OsArchitecture,
                    machineName = MachineName,
                    processorCount = ProcessorCount,
                    totalPhysicalMemory = TotalPhysicalMemory,
                    totalPhysicalMemoryFormatted = FormatBytes(TotalPhysicalMemory),
                    runtimeVersion = RuntimeVersion,
                    gitVersion = await GetGitVersionAsync()
                },
                paths = new
                {
                    configDirectory = _appPathService.ConfigDirectory,
                    cacheDirectory = _appPathService.CacheDirectory,
                    logDirectory = _appPathService.LogDirectory,
                    tempDirectory = _appPathService.TempDirectory,
                    databasePath = _appPathService.DatabasePath
                }
            };

            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            // Ensure directory exists
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(filePath, json);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    private static long GetWindowsMemory()
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "wmic",
                    Arguments = "ComputerSystem get TotalPhysicalMemory",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length >= 2 && long.TryParse(lines[1].Trim(), out var memory))
            {
                return memory;
            }
        }
        catch
        {
            // Fall through
        }
        return 0;
    }

    private static long GetLinuxMemory()
    {
        try
        {
            var memInfo = File.ReadAllText("/proc/meminfo");
            foreach (var line in memInfo.Split('\n'))
            {
                if (line.StartsWith("MemTotal:"))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && long.TryParse(parts[1], out var kb))
                    {
                        return kb * 1024; // Convert KB to bytes
                    }
                }
            }
        }
        catch
        {
            // Fall through
        }
        return 0;
    }

    private static long GetMacOsMemory()
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "sysctl",
                    Arguments = "-n hw.memsize",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            if (long.TryParse(output.Trim(), out var memory))
            {
                return memory;
            }
        }
        catch
        {
            // Fall through
        }
        return 0;
    }
}
