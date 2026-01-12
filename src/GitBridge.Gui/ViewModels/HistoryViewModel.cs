using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class HistoryViewModel : ViewModelBase
{
    private readonly IMigrationHistoryRepository _historyRepository;
    private readonly ILogger<HistoryViewModel> _logger;

    [ObservableProperty]
    private ObservableCollection<MigrationResult> _migrations = [];

    [ObservableProperty]
    private MigrationResult? _selectedMigration;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _filterStatus;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _successCount;

    [ObservableProperty]
    private int _failedCount;

    public string[] StatusFilters { get; } = ["All", "Success", "Failed", "Cancelled"];

    public HistoryViewModel(
        IMigrationHistoryRepository historyRepository,
        ILogger<HistoryViewModel> logger)
    {
        _historyRepository = historyRepository;
        _logger = logger;
        _filterStatus = "All";

        _ = LoadHistoryAsync();
    }

    async partial void OnFilterStatusChanged(string? value)
    {
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        IsLoading = true;
        try
        {
            var migrations = await _historyRepository.GetRecentAsync(100);

            // Apply filter
            var filtered = FilterStatus switch
            {
                "Success" => migrations.Where(m => m.Status == MigrationStatus.Success),
                "Failed" => migrations.Where(m => m.Status == MigrationStatus.Failed),
                "Cancelled" => migrations.Where(m => m.Status == MigrationStatus.Cancelled),
                _ => migrations
            };

            Migrations = new ObservableCollection<MigrationResult>(filtered);

            // Update counts
            TotalCount = migrations.Count();
            SuccessCount = migrations.Count(m => m.Status == MigrationStatus.Success);
            FailedCount = migrations.Count(m => m.Status == MigrationStatus.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load migration history");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void DeselectMigration()
    {
        SelectedMigration = null;
    }

    [RelayCommand]
    private async Task ClearOldHistoryAsync()
    {
        try
        {
            // Keep only the 10 most recent entries
            await _historyRepository.PruneOldEntriesAsync(10);
            await LoadHistoryAsync();
            _logger.LogInformation("Pruned old migration history entries");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to prune migration history");
        }
    }
}
