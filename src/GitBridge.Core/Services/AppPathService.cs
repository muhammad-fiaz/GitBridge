using GitBridge.Core.Abstractions;

namespace GitBridge.Core.Services;

/// <summary>
/// Service for managing application paths and directories.
/// </summary>
public class AppPathService : IAppPathService
{
    private const string AppIdentifier = "dev.fiaz.gitbridge";
    private const string AppFolderName = "GitBridge";
    private const string ConfigFileName = "gitbridge.config.json";
    private const string DatabaseFileName = "gitbridge.db";

    private string _cacheDirectory;
    private string _tempDirectory;
    private string _logDirectory;
    private string _configDirectory;

    public AppPathService()
    {
        // Initialize with default paths
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appDataBase = Path.Combine(localAppData, AppFolderName);

        _cacheDirectory = Path.Combine(appDataBase, "cache");
        _tempDirectory = Path.Combine(appDataBase, "temp");
        _logDirectory = Path.Combine(appDataBase, "logs");
        _configDirectory = appDataBase;

        EnsureDirectoriesExist();
    }

    /// <inheritdoc />
    public string AppId => AppIdentifier;

    /// <inheritdoc />
    public string AppDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppFolderName);

    /// <inheritdoc />
    public string CacheDirectory
    {
        get => _cacheDirectory;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Cache directory cannot be null or empty.", nameof(value));
            }
            _cacheDirectory = value;
            EnsureDirectoryExists(_cacheDirectory);
        }
    }

    /// <inheritdoc />
    public string TempDirectory
    {
        get => _tempDirectory;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Temp directory cannot be null or empty.", nameof(value));
            }
            _tempDirectory = value;
            EnsureDirectoryExists(_tempDirectory);
        }
    }

    /// <inheritdoc />
    public string LogDirectory
    {
        get => _logDirectory;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Log directory cannot be null or empty.", nameof(value));
            }
            _logDirectory = value;
            EnsureDirectoryExists(_logDirectory);
        }
    }

    /// <inheritdoc />
    public string ConfigDirectory
    {
        get => _configDirectory;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Config directory cannot be null or empty.", nameof(value));
            }
            _configDirectory = value;
            EnsureDirectoryExists(_configDirectory);
        }
    }

    /// <inheritdoc />
    public string DatabasePath => Path.Combine(AppDataDirectory, DatabaseFileName);

    /// <inheritdoc />
    public string ConfigFilePath => Path.Combine(ConfigDirectory, ConfigFileName);

    /// <inheritdoc />
    public void EnsureDirectoriesExist()
    {
        EnsureDirectoryExists(AppDataDirectory);
        EnsureDirectoryExists(_cacheDirectory);
        EnsureDirectoryExists(_tempDirectory);
        EnsureDirectoryExists(_logDirectory);
        EnsureDirectoryExists(_configDirectory);
    }

    /// <inheritdoc />
    public void ResetToDefaults()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appDataBase = Path.Combine(localAppData, AppFolderName);

        _cacheDirectory = Path.Combine(appDataBase, "cache");
        _tempDirectory = Path.Combine(appDataBase, "temp");
        _logDirectory = Path.Combine(appDataBase, "logs");
        _configDirectory = appDataBase;

        EnsureDirectoriesExist();
    }

    /// <inheritdoc />
    public int ClearCache()
    {
        return ClearDirectory(_cacheDirectory);
    }

    /// <inheritdoc />
    public int ClearTemp()
    {
        return ClearDirectory(_tempDirectory);
    }

    /// <inheritdoc />
    public long GetDirectorySize(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return 0;
        }

        return new DirectoryInfo(directoryPath)
            .EnumerateFiles("*", SearchOption.AllDirectories)
            .Sum(f => f.Length);
    }

    private static void EnsureDirectoryExists(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
    }

    private static int ClearDirectory(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return 0;
        }

        var deletedCount = 0;
        var di = new DirectoryInfo(directoryPath);

        foreach (var file in di.GetFiles())
        {
            try
            {
                file.Delete();
                deletedCount++;
            }
            catch
            {
                // Ignore files that can't be deleted
            }
        }

        foreach (var dir in di.GetDirectories())
        {
            try
            {
                dir.Delete(true);
                deletedCount++;
            }
            catch
            {
                // Ignore directories that can't be deleted
            }
        }

        return deletedCount;
    }
}
