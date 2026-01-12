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

public class ProviderConfigRepositoryTests : IDisposable
{
    private readonly GitBridgeDbContext _context;
    private readonly ProviderConfigRepository _repository;
    private readonly Mock<ILogger<ProviderConfigRepository>> _loggerMock;

    public ProviderConfigRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<GitBridgeDbContext>()
            .UseInMemoryDatabase(databaseName: $"GitBridgeTest_{Guid.NewGuid()}")
            .Options;

        _context = new GitBridgeDbContext(options);
        _loggerMock = new Mock<ILogger<ProviderConfigRepository>>();
        _repository = new ProviderConfigRepository(_context, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task CreateAsync_WithValidConfig_CreatesSuccessfully()
    {
        // Arrange
        var config = new ProviderConfig
        {
            Id = Guid.NewGuid(),
            Name = "Test GitHub",
            ProviderType = ProviderType.GitHub,
            IsDefault = true,
            AuthConfigId = Guid.NewGuid()
        };

        // Act
        await _repository.CreateAsync(config);
        var retrieved = await _repository.GetByIdAsync(config.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("Test GitHub");
        retrieved.ProviderType.Should().Be(ProviderType.GitHub);
        retrieved.IsDefault.Should().BeTrue();
    }

    [Fact]
    public async Task GetAllAsync_WithExistingName_ReturnsConfig()
    {
        // Arrange
        var config = new ProviderConfig
        {
            Id = Guid.NewGuid(),
            Name = "My GitLab",
            ProviderType = ProviderType.GitLab
        };
        await _repository.CreateAsync(config);

        // Act
        var all = await _repository.GetAllAsync();
        var result = all.FirstOrDefault(c => c.Name == "My GitLab");

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("My GitLab");
    }

    [Fact]
    public async Task GetAllAsync_WithNonExistingName_ReturnsNull()
    {
        // Act
        var all = await _repository.GetAllAsync();
        var result = all.FirstOrDefault(c => c.Name == "NonExistent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByTypeAsync_WithExistingType_ReturnsConfigs()
    {
        // Arrange
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "GitHub 1", ProviderType = ProviderType.GitHub });
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "GitHub 2", ProviderType = ProviderType.GitHub });
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "GitLab 1", ProviderType = ProviderType.GitLab });

        // Act
        var results = await _repository.GetByTypeAsync(ProviderType.GitHub);

        // Assert
        results.Should().HaveCount(2);
        results.Should().OnlyContain(c => c.ProviderType == ProviderType.GitHub);
    }

    [Fact]
    public async Task GetDefaultAsync_WithDefaultConfig_ReturnsDefault()
    {
        // Arrange
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "Not Default", ProviderType = ProviderType.GitHub, IsDefault = false });
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "Default", ProviderType = ProviderType.GitHub, IsDefault = true });

        // Act
        var result = await _repository.GetDefaultAsync(ProviderType.GitHub);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Default");
        result.IsDefault.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateAsync_WithValidConfig_UpdatesSuccessfully()
    {
        // Arrange
        var config = new ProviderConfig
        {
            Id = Guid.NewGuid(),
            Name = "Original",
            ProviderType = ProviderType.GitHub
        };
        await _repository.CreateAsync(config);

        // Act
        config.Name = "Updated";
        await _repository.UpdateAsync(config);
        var retrieved = await _repository.GetByIdAsync(config.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("Updated");
    }

    [Fact]
    public async Task DeleteAsync_WithExistingConfig_DeletesSuccessfully()
    {
        // Arrange
        var config = new ProviderConfig
        {
            Id = Guid.NewGuid(),
            Name = "To Delete",
            ProviderType = ProviderType.GitHub
        };
        await _repository.CreateAsync(config);

        // Act
        await _repository.DeleteAsync(config.Id);
        var retrieved = await _repository.GetByIdAsync(config.Id);

        // Assert
        retrieved.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllConfigs()
    {
        // Arrange
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "Config 1", ProviderType = ProviderType.GitHub });
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "Config 2", ProviderType = ProviderType.GitLab });
        await _repository.CreateAsync(new ProviderConfig { Id = Guid.NewGuid(), Name = "Config 3", ProviderType = ProviderType.Bitbucket });

        // Act
        var results = await _repository.GetAllAsync();

        // Assert
        results.Should().HaveCount(3);
    }
}
