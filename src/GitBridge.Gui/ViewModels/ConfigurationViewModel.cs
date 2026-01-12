using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Gui.ViewModels;

public partial class ConfigurationViewModel : ViewModelBase
{
    private readonly IProviderConfigRepository _configRepository;
    private readonly ISecureTokenStorage _tokenStorage;
    private readonly IGitProviderFactory _providerFactory;
    private readonly ILogger<ConfigurationViewModel> _logger;

    [ObservableProperty]
    private ObservableCollection<ProviderConfig> _configurations = [];

    [ObservableProperty]
    private ProviderConfig? _selectedConfiguration;

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private ProviderType _editProviderType = ProviderType.GitHub;

    [ObservableProperty]
    private string _editToken = string.Empty;

    [ObservableProperty]
    private string _editUsername = string.Empty;

    [ObservableProperty]
    private string _editBaseUrl = string.Empty;

    [ObservableProperty]
    private string _editApiBaseUrl = string.Empty;

    [ObservableProperty]
    private bool _editIsDefault;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _successMessage;

    [ObservableProperty]
    private bool _isTesting;

    [ObservableProperty]
    private string? _testResult;

    public ProviderType[] AvailableProviders { get; } =
    [
        ProviderType.GitHub,
        ProviderType.GitLab,
        ProviderType.Bitbucket,
        ProviderType.Codeberg,
        ProviderType.Local,
        ProviderType.Custom
    ];

    public ConfigurationViewModel(
        IProviderConfigRepository configRepository,
        ISecureTokenStorage tokenStorage,
        IGitProviderFactory providerFactory,
        ILogger<ConfigurationViewModel> logger)
    {
        _configRepository = configRepository;
        _tokenStorage = tokenStorage;
        _providerFactory = providerFactory;
        _logger = logger;

        _ = LoadConfigurationsAsync();
    }

    private async Task LoadConfigurationsAsync()
    {
        try
        {
            var configs = await _configRepository.GetAllAsync();
            Configurations = new ObservableCollection<ProviderConfig>(configs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load configurations");
            ErrorMessage = $"Failed to load configurations: {ex.Message}";
        }
    }

    [RelayCommand]
    private void NewConfiguration()
    {
        SelectedConfiguration = null;
        IsEditing = true;
        ClearEditForm();
        ClearMessages();
    }

    [RelayCommand]
    private async Task EditConfigurationAsync()
    {
        if (SelectedConfiguration is null)
            return;

        IsEditing = true;
        EditName = SelectedConfiguration.Name;
        EditProviderType = SelectedConfiguration.ProviderType;
        EditBaseUrl = SelectedConfiguration.BaseUrl ?? string.Empty;
        EditApiBaseUrl = SelectedConfiguration.ApiBaseUrl ?? string.Empty;
        EditIsDefault = SelectedConfiguration.IsDefault;
        EditUsername = string.Empty;

        // Load token if stored via AuthConfigId
        if (SelectedConfiguration.AuthConfigId.HasValue)
        {
            try
            {
                EditToken = await _tokenStorage.GetTokenAsync(SelectedConfiguration.AuthConfigId.Value.ToString()) ?? string.Empty;
            }
            catch
            {
                EditToken = string.Empty;
            }
        }
        else
        {
            EditToken = string.Empty;
        }

        ClearMessages();
    }

    [RelayCommand]
    private async Task SaveConfigurationAsync()
    {
        ClearMessages();

        if (string.IsNullOrWhiteSpace(EditName))
        {
            ErrorMessage = "Name is required";
            return;
        }

        try
        {
            Guid? authConfigId = SelectedConfiguration?.AuthConfigId;

            // Store token securely if provided
            if (!string.IsNullOrEmpty(EditToken))
            {
                var tokenId = authConfigId?.ToString() ?? $"provider_{EditName}_{Guid.NewGuid():N}";
                await _tokenStorage.StoreTokenAsync(tokenId, EditToken);
                authConfigId = Guid.TryParse(tokenId, out var parsedId) ? parsedId : Guid.NewGuid();
            }
            else if (SelectedConfiguration?.AuthConfigId.HasValue == true)
            {
                // Delete existing token if cleared
                await _tokenStorage.DeleteTokenAsync(SelectedConfiguration.AuthConfigId.Value.ToString());
                authConfigId = null;
            }

            var config = new ProviderConfig
            {
                Id = SelectedConfiguration?.Id ?? Guid.NewGuid(),
                Name = EditName,
                ProviderType = EditProviderType,
                BaseUrl = string.IsNullOrWhiteSpace(EditBaseUrl) ? string.Empty : EditBaseUrl,
                ApiBaseUrl = string.IsNullOrWhiteSpace(EditApiBaseUrl) ? null : EditApiBaseUrl,
                IsDefault = EditIsDefault,
                AuthConfigId = authConfigId
            };

            if (SelectedConfiguration is not null)
            {
                await _configRepository.UpdateAsync(config);
            }
            else
            {
                await _configRepository.CreateAsync(config);
            }

            await LoadConfigurationsAsync();
            IsEditing = false;
            SuccessMessage = $"Configuration '{EditName}' saved successfully";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save configuration");
            ErrorMessage = $"Failed to save configuration: {ex.Message}";
        }
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
        ClearEditForm();
        ClearMessages();
    }

    [RelayCommand]
    private async Task DeleteConfigurationAsync()
    {
        if (SelectedConfiguration is null)
            return;

        try
        {
            // Delete associated token
            if (SelectedConfiguration.AuthConfigId.HasValue)
            {
                await _tokenStorage.DeleteTokenAsync(SelectedConfiguration.AuthConfigId.Value.ToString());
            }

            await _configRepository.DeleteAsync(SelectedConfiguration.Id);
            await LoadConfigurationsAsync();
            SelectedConfiguration = null;
            SuccessMessage = "Configuration deleted successfully";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete configuration");
            ErrorMessage = $"Failed to delete configuration: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task TestConfigurationAsync()
    {
        if (string.IsNullOrWhiteSpace(EditName))
        {
            TestResult = "⚠ Please enter a name first";
            return;
        }

        IsTesting = true;
        TestResult = null;
        ClearMessages();

        try
        {
            var config = new ProviderConfig
            {
                ProviderType = EditProviderType,
                Name = EditName,
                BaseUrl = string.IsNullOrWhiteSpace(EditBaseUrl) ? string.Empty : EditBaseUrl
            };

            var provider = _providerFactory.CreateProvider(config);
            var isValid = await provider.ValidateAuthenticationAsync(EditToken);

            TestResult = isValid
                ? "✓ Authentication successful"
                : "✗ Authentication failed";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Configuration test failed");
            TestResult = $"✗ Test failed: {ex.Message}";
        }
        finally
        {
            IsTesting = false;
        }
    }

    private void ClearEditForm()
    {
        EditName = string.Empty;
        EditProviderType = ProviderType.GitHub;
        EditToken = string.Empty;
        EditUsername = string.Empty;
        EditBaseUrl = string.Empty;
        EditApiBaseUrl = string.Empty;
        EditIsDefault = false;
        TestResult = null;
    }

    private void ClearMessages()
    {
        ErrorMessage = null;
        SuccessMessage = null;
    }
}
