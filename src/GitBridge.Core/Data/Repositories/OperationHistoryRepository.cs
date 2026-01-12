using GitBridge.Core.Data.Entities;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Data.Repositories;

/// <summary>
/// Repository for managing operation history.
/// </summary>
public interface IOperationHistoryRepository
{
    Task<OperationHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OperationHistory>> GetRecentAsync(int count, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OperationHistory>> GetByMigrationIdAsync(Guid migrationId, CancellationToken cancellationToken = default);
    Task<OperationHistory> CreateAsync(OperationHistory history, CancellationToken cancellationToken = default);
    Task<int> PruneOldEntriesAsync(int maxEntries, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementation of operation history repository.
/// </summary>
public sealed class OperationHistoryRepository : IOperationHistoryRepository
{
    private readonly GitBridgeDbContext _context;
    private readonly ILogger<OperationHistoryRepository> _logger;

    public OperationHistoryRepository(GitBridgeDbContext context, ILogger<OperationHistoryRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<OperationHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.OperationHistory
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

        return entity is null ? null : MapToModel(entity);
    }

    public async Task<IReadOnlyList<OperationHistory>> GetRecentAsync(int count, CancellationToken cancellationToken = default)
    {
        var entities = await _context.OperationHistory
            .AsNoTracking()
            .OrderByDescending(e => e.StartedAt)
            .Take(count)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<IReadOnlyList<OperationHistory>> GetByMigrationIdAsync(Guid migrationId, CancellationToken cancellationToken = default)
    {
        var entities = await _context.OperationHistory
            .AsNoTracking()
            .Where(e => e.MigrationResultId == migrationId)
            .OrderBy(e => e.StartedAt)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToModel).ToList();
    }

    public async Task<OperationHistory> CreateAsync(OperationHistory history, CancellationToken cancellationToken = default)
    {
        var entity = MapToEntity(history);

        _context.OperationHistory.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug("Recorded operation: {Type} for {Repo}", history.OperationType, history.RepositoryName);
        return MapToModel(entity);
    }

    public async Task<int> PruneOldEntriesAsync(int maxEntries, CancellationToken cancellationToken = default)
    {
        var count = await _context.OperationHistory.CountAsync(cancellationToken);
        if (count <= maxEntries)
            return 0;

        var entriesToDelete = count - maxEntries;
        var oldestEntries = await _context.OperationHistory
            .OrderBy(e => e.StartedAt)
            .Take(entriesToDelete)
            .ToListAsync(cancellationToken);

        _context.OperationHistory.RemoveRange(oldestEntries);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Pruned {Count} old operation history entries", entriesToDelete);
        return entriesToDelete;
    }

    private static OperationHistory MapToModel(OperationHistoryEntity entity) => new()
    {
        Id = entity.Id,
        MigrationResultId = entity.MigrationResultId,
        OperationType = entity.OperationType,
        RepositoryName = entity.RepositoryName,
        SourceUrl = entity.SourceUrl,
        DestinationUrl = entity.DestinationUrl,
        StartedAt = entity.StartedAt,
        CompletedAt = entity.CompletedAt,
        IsSuccess = entity.IsSuccess,
        SizeBytes = entity.SizeBytes,
        ErrorSummary = entity.ErrorSummary,
        ObjectsTransferred = entity.ObjectsTransferred,
        BranchesTransferred = entity.BranchesTransferred
    };

    private static OperationHistoryEntity MapToEntity(OperationHistory model) => new()
    {
        Id = model.Id,
        MigrationResultId = model.MigrationResultId,
        OperationType = model.OperationType,
        RepositoryName = model.RepositoryName,
        SourceUrl = model.SourceUrl,
        DestinationUrl = model.DestinationUrl,
        StartedAt = model.StartedAt,
        CompletedAt = model.CompletedAt,
        IsSuccess = model.IsSuccess,
        SizeBytes = model.SizeBytes,
        ErrorSummary = model.ErrorSummary,
        ObjectsTransferred = model.ObjectsTransferred,
        BranchesTransferred = model.BranchesTransferred
    };
}
