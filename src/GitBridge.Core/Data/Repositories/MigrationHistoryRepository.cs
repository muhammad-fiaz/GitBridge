using GitBridge.Core.Data.Entities;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository for managing migration history.
/// </summary>
public interface IMigrationHistoryRepository
{
    Task<MigrationResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MigrationResult>> GetAllAsync(int? limit = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MigrationResult>> GetByStatusAsync(MigrationStatus status, int? limit = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MigrationResult>> GetRecentAsync(int count, CancellationToken cancellationToken = default);
    Task<MigrationResult> CreateAsync(MigrationResult result, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(MigrationStatus? status = null, CancellationToken cancellationToken = default);
    Task<int> PruneOldEntriesAsync(int maxEntries, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of migration history repository.
/// </summary>
public sealed class MigrationHistoryRepository : IMigrationHistoryRepository
{
    private readonly GitBridgeDbContext _context;
    private readonly ILogger<MigrationHistoryRepository> _logger;

    public MigrationHistoryRepository(GitBridgeDbContext context, ILogger<MigrationHistoryRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MigrationResult?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.MigrationHistory
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : MapToModel(entity);
    }

    public async Task<IReadOnlyList<MigrationResult>> GetAllAsync(int? limit = null, CancellationToken cancellationToken = default)
    {
        var query = _context.MigrationHistory
            .AsNoTracking()
            .OrderByDescending(e => e.StartedAt);

        var entities = limit.HasValue
            ? await query.Take(limit.Value).ToListAsync(cancellationToken)
            : await query.ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<IReadOnlyList<MigrationResult>> GetByStatusAsync(MigrationStatus status, int? limit = null, CancellationToken cancellationToken = default)
    {
        var query = _context.MigrationHistory
            .AsNoTracking()
            .Where(e => e.Status == status)
            .OrderByDescending(e => e.StartedAt);

        var entities = limit.HasValue
            ? await query.Take(limit.Value).ToListAsync(cancellationToken)
            : await query.ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<IReadOnlyList<MigrationResult>> GetRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        var entities = await _context.MigrationHistory
            .AsNoTracking()
            .OrderByDescending(e => e.StartedAt)
            .Take(count)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<MigrationResult> CreateAsync(MigrationResult result, CancellationToken cancellationToken = default)
    {
        var entity = MapToEntity(result);

        _context.MigrationHistory.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Recorded migration: {Source} -> {Dest} ({Status})",
            result.SourceRepository,
            result.DestinationRepository,
            result.Status);

        return MapToModel(entity);
    }

    public async Task<int> GetCountAsync(MigrationStatus? status = null, CancellationToken cancellationToken = default)
    {
        return status.HasValue
            ? await _context.MigrationHistory.CountAsync(e => e.Status == status.Value, cancellationToken)
            : await _context.MigrationHistory.CountAsync(cancellationToken);
    }

    public async Task<int> PruneOldEntriesAsync(int maxEntries, CancellationToken cancellationToken = default)
    {
        var count = await _context.MigrationHistory.CountAsync(cancellationToken);
        if (count <= maxEntries)
            return 0;

        var entriesToDelete = count - maxEntries;
        var oldestEntries = await _context.MigrationHistory
            .OrderBy(e => e.StartedAt)
            .Take(entriesToDelete)
            .ToListAsync(cancellationToken);

        _context.MigrationHistory.RemoveRange(oldestEntries);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Pruned {Count} old migration history entries", entriesToDelete);
        return entriesToDelete;
    }

    private static MigrationResult MapToModel(MigrationHistoryEntity entity) => new()
    {
        Id = entity.Id,
        Status = entity.Status,
        SourceProviderType = entity.SourceProviderType,
        DestinationProviderType = entity.DestinationProviderType,
        SourceRepository = entity.SourceRepository,
        DestinationRepository = entity.DestinationRepository,
        OperationMode = entity.OperationMode,
        StartedAt = entity.StartedAt,
        CompletedAt = entity.CompletedAt,
        RepositorySizeBytes = entity.RepositorySizeBytes,
        ErrorMessage = entity.ErrorMessage,
        ErrorCode = entity.ErrorCode
    };

    private static MigrationHistoryEntity MapToEntity(MigrationResult model) => new()
    {
        Id = model.Id,
        Status = model.Status,
        SourceProviderType = model.SourceProviderType,
        DestinationProviderType = model.DestinationProviderType,
        SourceRepository = model.SourceRepository,
        DestinationRepository = model.DestinationRepository,
        OperationMode = model.OperationMode,
        StartedAt = model.StartedAt,
        CompletedAt = model.CompletedAt,
        RepositorySizeBytes = model.RepositorySizeBytes,
        ErrorMessage = model.ErrorMessage,
        ErrorCode = model.ErrorCode
    };
}
