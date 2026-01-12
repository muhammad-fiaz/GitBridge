using FluentAssertions;
using GitBridge.Core.Data;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GitBridge.Tests.Data;

public class MigrationHistoryRepositoryTests : IDisposable
{
    private readonly GitBridgeDbContext _context;
    private readonly MigrationHistoryRepository _repository;
    private readonly Mock<ILogger<MigrationHistoryRepository>> _loggerMock;

    public MigrationHistoryRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<GitBridgeDbContext>()
            .UseInMemoryDatabase(databaseName: $"GitBridgeTest_{Guid.NewGuid()}")
            .Options;

        _context = new GitBridgeDbContext(options);
        _loggerMock = new Mock<ILogger<MigrationHistoryRepository>>();
        _repository = new MigrationHistoryRepository(_context, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task CreateAsync_WithValidResult_CreatesSuccessfully()
    {
        // Arrange
        var result = new MigrationResult
        {
            Id = Guid.NewGuid(),
            Status = MigrationStatus.Success,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            CompletedAt = DateTimeOffset.UtcNow,
            RepositorySizeBytes = 1024 * 1024,
            SourceProviderType = ProviderType.GitHub,
            DestinationProviderType = ProviderType.GitLab,
            SourceRepository = "owner/source-repo",
            DestinationRepository = "owner/dest-repo"
        };

        // Act
        await _repository.CreateAsync(result);
        var retrieved = await _repository.GetByIdAsync(result.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Status.Should().Be(MigrationStatus.Success);
        retrieved.RepositorySizeBytes.Should().Be(1024 * 1024);
    }

    [Fact]
    public async Task GetRecentAsync_WithMultipleResults_ReturnsInOrder()
    {
        // Arrange
        for (int i = 0; i < 5; i++)
        {
            await _repository.CreateAsync(new MigrationResult
            {
                Id = Guid.NewGuid(),
                Status = MigrationStatus.Success,
                StartedAt = DateTimeOffset.UtcNow.AddDays(-i),
                CompletedAt = DateTimeOffset.UtcNow.AddDays(-i).AddMinutes(5)
            });
        }

        // Act
        var results = await _repository.GetRecentAsync(3);

        // Assert
        results.Should().HaveCount(3);
        results.Should().BeInDescendingOrder(r => r.StartedAt);
    }

    [Fact]
    public async Task GetByStatusAsync_WithMixedStatuses_ReturnsFiltered()
    {
        // Arrange
        await _repository.CreateAsync(CreateMigrationResult(MigrationStatus.Success));
        await _repository.CreateAsync(CreateMigrationResult(MigrationStatus.Success));
        await _repository.CreateAsync(CreateMigrationResult(MigrationStatus.Failed));
        await _repository.CreateAsync(CreateMigrationResult(MigrationStatus.Cancelled));

        // Act
        var successful = await _repository.GetByStatusAsync(MigrationStatus.Success);
        var failed = await _repository.GetByStatusAsync(MigrationStatus.Failed);

        // Assert
        successful.Should().HaveCount(2);
        failed.Should().HaveCount(1);
    }

    [Fact]
    public async Task PruneOldEntriesAsync_WithMoreThanMaxEntries_PrunesOldest()
    {
        // Arrange
        for (int i = 0; i < 5; i++)
        {
            await _repository.CreateAsync(CreateMigrationResult(MigrationStatus.Success));
        }

        // Act
        var pruned = await _repository.PruneOldEntriesAsync(3);

        // Assert
        var remaining = await _repository.GetAllAsync();
        remaining.Should().HaveCount(3);
    }

    private static MigrationResult CreateMigrationResult(MigrationStatus status)
    {
        return new MigrationResult
        {
            Id = Guid.NewGuid(),
            Status = status,
            StartedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            CompletedAt = DateTimeOffset.UtcNow,
            SourceRepository = "owner/source-repo",
            DestinationRepository = "owner/dest-repo"
        };
    }
}
