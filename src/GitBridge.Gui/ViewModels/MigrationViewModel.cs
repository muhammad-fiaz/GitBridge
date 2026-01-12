using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class MigrationViewModel : ViewModelBase
{
    private readonly IRepoMigrator _migrator;
    private readonly IGitProviderFactory _providerFactory;
    private readonly IGitEngine _gitEngine;
    private readonly IProviderConfigRepository _configRepository;
    private readonly ISecureTokenStorage _tokenStorage;
    private readonly ILogger<MigrationViewModel> _logger;
    private CancellationTokenSource? _cancellationTokenSource;

    #region Provider Selection Properties

    [ObservableProperty]
    private ObservableCollection<ProviderConfig> _savedConfigurations = [];

    [ObservableProperty]
    private ProviderConfig? _selectedSourceConfig;

    [ObservableProperty]
    private ProviderConfig? _selectedDestinationConfig;

    [ObservableProperty]
    private bool _isFetchingRepos;

    [ObservableProperty]
    private ObservableCollection<RepositoryInfo> _fetchedSourceRepos = [];

    [ObservableProperty]
    private ObservableCollection<RepositoryInfo> _fetchedDestinationRepos = [];

    public bool HasSavedConfigurations => SavedConfigurations.Count > 0;
    public bool HasFetchedSourceRepos => FetchedSourceRepos.Count > 0;
    public bool HasFetchedDestinationRepos => FetchedDestinationRepos.Count > 0;
    public bool CanFetchSourceRepos => SelectedSourceConfig != null && !IsFetchingRepos;
    public bool CanFetchDestinationRepos => SelectedDestinationConfig != null && !IsFetchingRepos;

    #endregion

    #region Migration Entries

    [ObservableProperty]
    private ObservableCollection<MigrationEntryViewModel> _migrationEntries = [];

    #endregion

    #region Migration Options

    [ObservableProperty]
    private bool _useMirrorMode;

    #endregion

    #region Progress and Status Properties

    [ObservableProperty]
    private bool _isMigrating;

    [ObservableProperty]
    private int _progressPercent;

    [ObservableProperty]
    private string _progressPhase = string.Empty;

    [ObservableProperty]
    private string _progressMessage = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _successMessage;

    [ObservableProperty]
    private bool _isGitAvailable;

    [ObservableProperty]
    private string _gitVersion = string.Empty;

    #endregion

    public ProviderType[] AvailableProviders { get; } =
    [
        ProviderType.GitHub,
        ProviderType.GitLab,
        ProviderType.Bitbucket,
        ProviderType.Codeberg,
        ProviderType.Local,
        ProviderType.Custom
    ];

    public MigrationViewModel(
        IRepoMigrator migrator,
        IGitProviderFactory providerFactory,
        IGitEngine gitEngine,
        IProviderConfigRepository configRepository,
        ISecureTokenStorage tokenStorage,
        ILogger<MigrationViewModel> logger)
    {
        _migrator = migrator;
        _providerFactory = providerFactory;
        _gitEngine = gitEngine;
        _configRepository = configRepository;
        _tokenStorage = tokenStorage;
        _logger = logger;

        // Initialize with one empty migration entry
        MigrationEntries.Add(new MigrationEntryViewModel(this, 1));

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            IsGitAvailable = await _gitEngine.IsGitAvailableAsync();
            if (IsGitAvailable)
            {
                GitVersion = await _gitEngine.GetGitVersionAsync();
            }
            else
            {
                ErrorMessage = "Git is not available. Please install Git to use GitBridge.";
            }

            // Load saved configurations
            var configs = await _configRepository.GetAllAsync();
            SavedConfigurations = new ObservableCollection<ProviderConfig>(configs);
            OnPropertyChanged(nameof(HasSavedConfigurations));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize migration view");
            ErrorMessage = $"Initialization failed: {ex.Message}";
        }
    }

    partial void OnSelectedSourceConfigChanged(ProviderConfig? value)
    {
        OnPropertyChanged(nameof(CanFetchSourceRepos));
    }

    partial void OnSelectedDestinationConfigChanged(ProviderConfig? value)
    {
        OnPropertyChanged(nameof(CanFetchDestinationRepos));
    }

    partial void OnIsFetchingReposChanged(bool value)
    {
        OnPropertyChanged(nameof(CanFetchSourceRepos));
        OnPropertyChanged(nameof(CanFetchDestinationRepos));
    }

    #region Fetch Repository Commands

    [RelayCommand]
    private async Task FetchSourceRepositoriesAsync()
    {
        if (SelectedSourceConfig == null)
            return;

        ClearMessages();
        IsFetchingRepos = true;
        FetchedSourceRepos.Clear();

        try
        {
            var repos = await FetchRepositoriesFromProviderAsync(SelectedSourceConfig);
            FetchedSourceRepos = new ObservableCollection<RepositoryInfo>(repos);
            OnPropertyChanged(nameof(HasFetchedSourceRepos));

            if (repos.Count == 0)
            {
                ErrorMessage = "No repositories found. Make sure your token has the correct permissions.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch source repositories");
            ErrorMessage = $"Failed to fetch repositories: {ex.Message}";
        }
        finally
        {
            IsFetchingRepos = false;
        }
    }

    [RelayCommand]
    private async Task FetchDestinationRepositoriesAsync()
    {
        if (SelectedDestinationConfig == null)
            return;

        ClearMessages();
        IsFetchingRepos = true;
        FetchedDestinationRepos.Clear();

        try
        {
            var repos = await FetchRepositoriesFromProviderAsync(SelectedDestinationConfig);
            FetchedDestinationRepos = new ObservableCollection<RepositoryInfo>(repos);
            OnPropertyChanged(nameof(HasFetchedDestinationRepos));

            if (repos.Count == 0)
            {
                ErrorMessage = "No repositories found. Make sure your token has the correct permissions.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch destination repositories");
            ErrorMessage = $"Failed to fetch repositories: {ex.Message}";
        }
        finally
        {
            IsFetchingRepos = false;
        }
    }

    private async Task<List<RepositoryInfo>> FetchRepositoriesFromProviderAsync(ProviderConfig config)
    {
        // Get token from secure storage
        string? token = null;
        if (config.AuthConfigId.HasValue)
        {
            token = await _tokenStorage.GetTokenAsync(config.AuthConfigId.Value.ToString());
        }

        var provider = _providerFactory.CreateProvider(config);
        if (provider == null)
        {
            throw new InvalidOperationException($"Provider {config.ProviderType} not supported");
        }

        // Use authenticated user - passing empty string typically returns repos for the authenticated user
        var repoList = await provider.ListRepositoriesAsync(string.Empty, token);
        return repoList.ToList();
    }

    #endregion

    #region Migration Entry Commands

    [RelayCommand]
    private void AddMigrationEntry()
    {
        var entryNumber = MigrationEntries.Count + 1;
        MigrationEntries.Add(new MigrationEntryViewModel(this, entryNumber));
        UpdateEntryNumbers();
    }

    [RelayCommand]
    private void RemoveMigrationEntry(MigrationEntryViewModel entry)
    {
        if (MigrationEntries.Count > 1)
        {
            MigrationEntries.Remove(entry);
            UpdateEntryNumbers();
        }
    }

    private void UpdateEntryNumbers()
    {
        for (int i = 0; i < MigrationEntries.Count; i++)
        {
            MigrationEntries[i].EntryNumber = i + 1;
        }
    }

    #endregion

    #region Migration Commands

    [RelayCommand(CanExecute = nameof(CanStartMigration))]
    private async Task StartMigrationAsync()
    {
        ClearMessages();
        IsMigrating = true;
        ProgressPercent = 0;
        ProgressPhase = "Initializing";
        ProgressMessage = "Starting migration...";

        _cancellationTokenSource = new CancellationTokenSource();

        try
        {
            var entries = MigrationEntries
                .Where(e => !string.IsNullOrWhiteSpace(e.GetSourceUrl()) &&
                           !string.IsNullOrWhiteSpace(e.GetDestinationUrl()))
                .ToList();

            if (entries.Count == 0)
            {
                ErrorMessage = "No valid migration entries. Please add source and destination URLs.";
                return;
            }

            int completed = 0;
            int total = entries.Count;

            foreach (var entry in entries)
            {
                if (_cancellationTokenSource.Token.IsCancellationRequested)
                    break;

                entry.StatusText = "Migrating...";
                ProgressPhase = $"Migrating {completed + 1}/{total}";
                ProgressMessage = $"Source: {entry.GetSourceUrl()}";

                try
                {
                    // Get source provider config
                    var sourceConfig = SelectedSourceConfig ?? CreateProviderConfigForEntry(entry.SourceProvider);
                    var destConfig = SelectedDestinationConfig ?? CreateProviderConfigForEntry(entry.DestinationProvider);

                    // Create repository info
                    var sourceRepo = entry.SelectedSourceRepo ?? new RepositoryInfo
                    {
                        Name = ExtractRepoName(entry.GetSourceUrl()),
                        FullName = entry.GetSourceUrl(),
                        CloneUrl = entry.GetSourceUrl()
                    };

                    var destRepo = entry.SelectedDestinationRepo ?? new RepositoryInfo
                    {
                        Name = ExtractRepoName(entry.GetDestinationUrl()),
                        FullName = entry.GetDestinationUrl(),
                        CloneUrl = entry.GetDestinationUrl()
                    };

                    var config = new MigrationConfig
                    {
                        SourceProvider = sourceConfig,
                        DestinationProvider = destConfig,
                        SourceRepository = sourceRepo,
                        DestinationRepository = destRepo,
                        OperationMode = UseMirrorMode ? GitOperationMode.Mirror : GitOperationMode.Clone
                    };

                    // Get tokens if we have auth configs
                    if (sourceConfig.AuthConfigId.HasValue)
                    {
                        config.SourceToken = await _tokenStorage.GetTokenAsync(sourceConfig.AuthConfigId.Value.ToString());
                    }
                    if (destConfig.AuthConfigId.HasValue)
                    {
                        config.DestinationToken = await _tokenStorage.GetTokenAsync(destConfig.AuthConfigId.Value.ToString());
                    }

                    var result = await _migrator.MigrateAsync(config, null, _cancellationTokenSource.Token);

                    entry.StatusText = result.IsSuccess ? "Complete" : "Failed";
                }
                catch (Exception ex)
                {
                    entry.StatusText = $"Error: {ex.Message}";
                    _logger.LogError(ex, "Migration failed for entry");
                }

                completed++;
                ProgressPercent = (int)((completed / (double)total) * 100);
            }

            SuccessMessage = $"Migration complete! {completed}/{total} entries processed.";
        }
        catch (OperationCanceledException)
        {
            ErrorMessage = "Migration was cancelled";
            _logger.LogInformation("Migration was cancelled by user");
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Migration failed: {ex.Message}";
            _logger.LogError(ex, "Migration failed with exception");
        }
        finally
        {
            IsMigrating = false;
            _cancellationTokenSource?.Dispose();
            _cancellationTokenSource = null;
        }
    }

    private ProviderConfig CreateProviderConfigForEntry(ProviderType providerType)
    {
        return providerType switch
        {
            ProviderType.GitHub => ProviderConfig.CreateGitHub(),
            ProviderType.GitLab => ProviderConfig.CreateGitLab(),
            ProviderType.Bitbucket => ProviderConfig.CreateBitbucket(),
            ProviderType.Codeberg => ProviderConfig.CreateCodeberg(),
            ProviderType.Local => ProviderConfig.CreateLocal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            _ => new ProviderConfig { Name = "Custom", ProviderType = providerType }
        };
    }

    private static string ExtractRepoName(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return string.Empty;

        var parts = url.TrimEnd('/').Split('/');
        var name = parts.LastOrDefault() ?? string.Empty;
        if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^4];
        }
        return name;
    }

    private bool CanStartMigration() => IsGitAvailable && !IsMigrating && MigrationEntries.Count > 0;

    [RelayCommand]
    private void CancelMigration()
    {
        _cancellationTokenSource?.Cancel();
    }

    [RelayCommand]
    private void ClearForm()
    {
        MigrationEntries.Clear();
        MigrationEntries.Add(new MigrationEntryViewModel(this, 1));
        FetchedSourceRepos.Clear();
        FetchedDestinationRepos.Clear();
        SelectedSourceConfig = null;
        SelectedDestinationConfig = null;
        OnPropertyChanged(nameof(HasFetchedSourceRepos));
        OnPropertyChanged(nameof(HasFetchedDestinationRepos));
        ClearMessages();
    }

    private void ClearMessages()
    {
        ErrorMessage = null;
        SuccessMessage = null;
    }

    #endregion
}

/// <summary>
/// ViewModel for a migration entry (source -> destination pair).
/// </summary>
public partial class MigrationEntryViewModel : ObservableObject
{
    private readonly MigrationViewModel _parent;

    [ObservableProperty]
    private int _entryNumber;

    [ObservableProperty]
    private string _sourceUrl = string.Empty;

    [ObservableProperty]
    private string _destinationUrl = string.Empty;

    [ObservableProperty]
    private ProviderType _sourceProvider = ProviderType.GitHub;

    [ObservableProperty]
    private ProviderType _destinationProvider = ProviderType.GitHub;

    [ObservableProperty]
    private RepositoryInfo? _selectedSourceRepo;

    [ObservableProperty]
    private RepositoryInfo? _selectedDestinationRepo;

    [ObservableProperty]
    private string? _statusText;

    public MigrationEntryViewModel(MigrationViewModel parent, int entryNumber)
    {
        _parent = parent;
        _entryNumber = entryNumber;
    }

    public ProviderType[] AvailableProviders => _parent.AvailableProviders;

    partial void OnSelectedSourceRepoChanged(RepositoryInfo? value)
    {
        if (value != null)
        {
            SourceUrl = value.CloneUrl;
        }
    }

    partial void OnSelectedDestinationRepoChanged(RepositoryInfo? value)
    {
        if (value != null)
        {
            DestinationUrl = value.CloneUrl;
        }
    }

    public string GetSourceUrl() => SelectedSourceRepo?.CloneUrl ?? SourceUrl;
    public string GetDestinationUrl() => SelectedDestinationRepo?.CloneUrl ?? DestinationUrl;
}
