using GitBridge.Core.Data.Entities;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository for managing authentication configurations.
/// </summary>
public interface IAuthConfigRepository
{
    Task<AuthConfig?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuthConfig>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<AuthConfig> CreateAsync(AuthConfig config, CancellationToken cancellationToken = default);
    Task<AuthConfig> UpdateAsync(AuthConfig config, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateLastUsedAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of authentication configuration repository.
/// </summary>
public sealed class AuthConfigRepository : IAuthConfigRepository
{
    private readonly GitBridgeDbContext _context;
    private readonly ILogger<AuthConfigRepository> _logger;

    public AuthConfigRepository(GitBridgeDbContext context, ILogger<AuthConfigRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<AuthConfig?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.AuthConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : MapToModel(entity);
    }

    public async Task<IReadOnlyList<AuthConfig>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _context.AuthConfigs
            .AsNoTracking()
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<AuthConfig> CreateAsync(AuthConfig config, CancellationToken cancellationToken = default)
    {
        var entity = MapToEntity(config);
        entity.CreatedAt = DateTimeOffset.UtcNow;

        _context.AuthConfigs.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created auth config: {Name} ({Type})", config.Name, config.AuthenticationType);
        return MapToModel(entity);
    }

    public async Task<AuthConfig> UpdateAsync(AuthConfig config, CancellationToken cancellationToken = default)
    {
        var entity = await _context.AuthConfigs.FindAsync([config.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Auth config not found: {config.Id}");

        entity.Name = config.Name;
        entity.AuthenticationType = config.AuthenticationType;
        entity.TokenSource = config.TokenSource;
        entity.EnvironmentVariableName = config.EnvironmentVariableName;
        entity.TokenReferenceId = config.TokenReferenceId;
        entity.Username = config.Username;
        entity.ExpiresAt = config.ExpiresAt;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated auth config: {Name} ({Id})", config.Name, config.Id);
        return MapToModel(entity);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.AuthConfigs.FindAsync([id], cancellationToken);
        if (entity is null)
            return false;

        _context.AuthConfigs.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Deleted auth config: {Id}", id);
        return true;
    }

    public async Task UpdateLastUsedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.AuthConfigs.FindAsync([id], cancellationToken);
        if (entity is not null)
        {
            entity.LastUsedAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private static AuthConfig MapToModel(AuthConfigEntity entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        AuthenticationType = entity.AuthenticationType,
        TokenSource = entity.TokenSource,
        EnvironmentVariableName = entity.EnvironmentVariableName,
        TokenReferenceId = entity.TokenReferenceId,
        Username = entity.Username,
        ExpiresAt = entity.ExpiresAt,
        CreatedAt = entity.CreatedAt,
        LastUsedAt = entity.LastUsedAt
    };

    private static AuthConfigEntity MapToEntity(AuthConfig model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        AuthenticationType = model.AuthenticationType,
        TokenSource = model.TokenSource,
        EnvironmentVariableName = model.EnvironmentVariableName,
        TokenReferenceId = model.TokenReferenceId,
        Username = model.Username,
        ExpiresAt = model.ExpiresAt,
        CreatedAt = model.CreatedAt,
        LastUsedAt = model.LastUsedAt
    };
}
