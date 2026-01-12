using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository interface for destination profiles (DEPRECATED - No longer used).
/// </summary>
public interface IDestinationProfileRepository
{
    Task<DestinationProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DestinationProfile?> GetDefaultAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DestinationProfile>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DestinationProfile>> GetEnabledAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DestinationProfile>> GetByTypeAsync(ProviderType providerType, CancellationToken cancellationToken = default);
    Task<DestinationProfile> CreateAsync(DestinationProfile profile, CancellationToken cancellationToken = default);
    Task<DestinationProfile> UpdateAsync(DestinationProfile profile, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SetDefaultAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Repository implementation for destination profiles (DEPRECATED - Returns empty results).
/// </summary>
public sealed class DestinationProfileRepository : IDestinationProfileRepository
{
    private readonly ILogger<DestinationProfileRepository> _logger;

    public DestinationProfileRepository(GitBridgeDbContext context, ILogger<DestinationProfileRepository> logger)
    {
        _logger = logger;
    }

    public Task<DestinationProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult<DestinationProfile?>(null);

    public Task<DestinationProfile?> GetDefaultAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<DestinationProfile?>(null);

    public Task<IReadOnlyList<DestinationProfile>> GetAllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DestinationProfile>>(Array.Empty<DestinationProfile>());

    public Task<IReadOnlyList<DestinationProfile>> GetEnabledAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DestinationProfile>>(Array.Empty<DestinationProfile>());

    public Task<IReadOnlyList<DestinationProfile>> GetByTypeAsync(ProviderType providerType, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DestinationProfile>>(Array.Empty<DestinationProfile>());

    public Task<DestinationProfile> CreateAsync(DestinationProfile profile, CancellationToken cancellationToken = default)
        => Task.FromResult(profile);

    public Task<DestinationProfile> UpdateAsync(DestinationProfile profile, CancellationToken cancellationToken = default)
        => Task.FromResult(profile);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<bool> SetDefaultAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
