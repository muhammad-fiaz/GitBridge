using System.Text.Json;
using GitBridge.Core.Data.Entities;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository for managing provider configurations.
/// </summary>
public interface IProviderConfigRepository
{
    Task<ProviderConfig?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProviderConfig?> GetDefaultAsync(ProviderType providerType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProviderConfig>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProviderConfig>> GetByTypeAsync(ProviderType providerType, CancellationToken cancellationToken = default);
    Task<ProviderConfig> CreateAsync(ProviderConfig config, CancellationToken cancellationToken = default);
    Task<ProviderConfig> UpdateAsync(ProviderConfig config, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task SetDefaultAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of provider configuration repository.
/// </summary>
public sealed class ProviderConfigRepository : IProviderConfigRepository
{
    private readonly GitBridgeDbContext _context;
    private readonly ILogger<ProviderConfigRepository> _logger;

    public ProviderConfigRepository(GitBridgeDbContext context, ILogger<ProviderConfigRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ProviderConfig?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ProviderConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : MapToModel(entity);
    }

    public async Task<ProviderConfig?> GetDefaultAsync(ProviderType providerType, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ProviderConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ProviderType == providerType && e.IsDefault, cancellationToken);

        return entity is null ? null : MapToModel(entity);
    }

    public async Task<IReadOnlyList<ProviderConfig>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.ProviderConfigs
            .AsNoTracking()
            .OrderBy(e => e.ProviderType)
            .ThenBy(e => e.Name)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<IReadOnlyList<ProviderConfig>> GetByTypeAsync(ProviderType providerType, CancellationToken cancellationToken = default)
    {
        var entities = await _context.ProviderConfigs
            .AsNoTracking()
            .Where(e => e.ProviderType == providerType)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<ProviderConfig> CreateAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        var entity = MapToEntity(config);
        entity.CreatedAt = DateTimeOffset.UtcNow;
        entity.ModifiedAt = DateTimeOffset.UtcNow;

        _context.ProviderConfigs.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created provider config: {Name} ({Type})", config.Name, config.ProviderType);
        return MapToModel(entity);
    }

    public async Task<ProviderConfig> UpdateAsync(ProviderConfig config, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ProviderConfigs.FindAsync([config.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Provider config not found: {config.Id}");

        entity.Name = config.Name;
        entity.BaseUrl = config.BaseUrl;
        entity.ApiBaseUrl = config.ApiBaseUrl;
        entity.CustomHeadersJson = JsonSerializer.Serialize(config.CustomHeaders);
        entity.AuthConfigId = config.AuthConfigId;
        entity.CapabilitiesJson = config.Capabilities is not null
            ? JsonSerializer.Serialize(config.Capabilities)
            : null;
        entity.IsDefault = config.IsDefault;
        entity.ModifiedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated provider config: {Name} ({Id})", config.Name, config.Id);
        return MapToModel(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ProviderConfigs.FindAsync([id], cancellationToken);
        if (entity is null)
            return false;

        _context.ProviderConfigs.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted provider config: {Id}", id);
        return true;
    }

    public async Task SetDefaultAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ProviderConfigs.FindAsync([id], cancellationToken)
            ?? throw new InvalidOperationException($"Provider config not found: {id}");

        // Clear other defaults of the same type
        var sameTypeConfigs = await _context.ProviderConfigs
            .Where(e => e.ProviderType == entity.ProviderType && e.Id != id)
            .ToListAsync(cancellationToken);

        foreach (var config in sameTypeConfigs)
        {
            config.IsDefault = false;
        }

        entity.IsDefault = true;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Set default provider config: {Id}", id);
    }

    private static ProviderConfig MapToModel(ProviderConfigEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        ProviderType = entity.ProviderType,
        BaseUrl = entity.BaseUrl,
        ApiBaseUrl = entity.ApiBaseUrl,
        CustomHeaders = !string.IsNullOrEmpty(entity.CustomHeadersJson)
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(entity.CustomHeadersJson) ?? new()
            : new(),
        AuthConfigId = entity.AuthConfigId,
        Capabilities = !string.IsNullOrEmpty(entity.CapabilitiesJson)
            ? JsonSerializer.Deserialize<ProviderCapabilities>(entity.CapabilitiesJson)
            : null,
        IsDefault = entity.IsDefault,
        CreatedAt = entity.CreatedAt,
        ModifiedAt = entity.ModifiedAt
    };

    private static ProviderConfigEntity MapToEntity(ProviderConfig model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        ProviderType = model.ProviderType,
        BaseUrl = model.BaseUrl,
        ApiBaseUrl = model.ApiBaseUrl,
        CustomHeadersJson = JsonSerializer.Serialize(model.CustomHeaders),
        AuthConfigId = model.AuthConfigId,
        CapabilitiesJson = model.Capabilities is not null
            ? JsonSerializer.Serialize(model.Capabilities)
            : null,
        IsDefault = model.IsDefault,
        CreatedAt = model.CreatedAt,
        ModifiedAt = model.ModifiedAt
    };
}
