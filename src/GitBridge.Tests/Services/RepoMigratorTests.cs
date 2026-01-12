using FluentAssertions;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Data.Repositories;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using GitBridge.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GitBridge.Tests.Services;

public class RepoMigratorTests
{
    private readonly Mock<IGitProviderFactory> _providerFactoryMock;
    private readonly Mock<IGitEngine> _gitEngineMock;
    private readonly Mock<IMigrationHistoryRepository> _migrationHistoryMock;
    private readonly Mock<ILogger<RepoMigrator>> _loggerMock;
    private readonly RepoMigrator _migrator;

    public RepoMigratorTests()
    {
        _providerFactoryMock = new Mock<IGitProviderFactory>();
        _gitEngineMock = new Mock<IGitEngine>();
        _migrationHistoryMock = new Mock<IMigrationHistoryRepository>();
        _loggerMock = new Mock<ILogger<RepoMigrator>>();

        _gitEngineMock.Setup(g => g.IsGitAvailableAsync()).ReturnsAsync(true);

        // Setup provider factory to return mock providers
        var mockProvider = new Mock<IGitProvider>();
        mockProvider.Setup(p => p.ValidateAuthenticationAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _providerFactoryMock.Setup(f => f.CreateProvider(It.IsAny<ProviderConfig>()))
            .Returns(mockProvider.Object);

        _migrator = new RepoMigrator(
            _providerFactoryMock.Object,
            _gitEngineMock.Object,
            _migrationHistoryMock.Object,
            _loggerMock.Object);
    }

    private static MigrationConfig CreateTestConfig(ProviderType sourceType, ProviderType destType)
    {
        return new MigrationConfig
        {
            SourceProvider = new ProviderConfig
            {
                Name = $"{sourceType} Source",
                ProviderType = sourceType,
                BaseUrl = sourceType == ProviderType.Local ? "" : $"https://{sourceType.ToString().ToLower()}.com"
            },
            DestinationProvider = new ProviderConfig
            {
                Name = $"{destType} Destination",
                ProviderType = destType,
                BaseUrl = destType == ProviderType.Local ? "" : $"https://{destType.ToString().ToLower()}.com"
            },
            SourceRepository = new RepositoryInfo
            {
                Name = "source-repo",
                FullName = "owner/source-repo",
                Owner = "owner",
                CloneUrl = sourceType == ProviderType.Local
                    ? "C:\\repos\\source-repo"
                    : $"https://{sourceType.ToString().ToLower()}.com/owner/source-repo.git",
                LocalPath = sourceType == ProviderType.Local ? "C:\\repos\\source-repo" : null
            },
            DestinationRepository = new RepositoryInfo
            {
                Name = "dest-repo",
                FullName = "owner/dest-repo",
                Owner = "owner",
                CloneUrl = destType == ProviderType.Local
                    ? "C:\\repos\\dest-repo"
                    : $"https://{destType.ToString().ToLower()}.com/owner/dest-repo.git",
                LocalPath = destType == ProviderType.Local ? "C:\\repos\\dest-repo" : null
            }
        };
    }

    [Fact]
    public void MigrationConfig_Direction_ProviderToProvider_ReturnsCorrectDirection()
    {
        // Arrange
        var config = CreateTestConfig(ProviderType.GitHub, ProviderType.GitLab);

        // Act
        var direction = config.Direction;

        // Assert
        direction.Should().Be(MigrationDirection.ProviderToProvider);
    }

    [Fact]
    public void MigrationConfig_Direction_LocalToProvider_ReturnsCorrectDirection()
    {
        // Arrange
        var config = CreateTestConfig(ProviderType.Local, ProviderType.GitHub);

        // Act
        var direction = config.Direction;

        // Assert
        direction.Should().Be(MigrationDirection.LocalToProvider);
    }

    [Fact]
    public void MigrationConfig_Direction_ProviderToLocal_ReturnsCorrectDirection()
    {
        // Arrange
        var config = CreateTestConfig(ProviderType.GitHub, ProviderType.Local);

        // Act
        var direction = config.Direction;

        // Assert
        direction.Should().Be(MigrationDirection.ProviderToLocal);
    }

    [Fact]
    public void MigrationConfig_Direction_LocalToLocal_ReturnsCorrectDirection()
    {
        // Arrange
        var config = CreateTestConfig(ProviderType.Local, ProviderType.Local);

        // Act
        var direction = config.Direction;

        // Assert
        direction.Should().Be(MigrationDirection.LocalToLocal);
    }

    [Fact]
    public async Task ValidateConfigurationAsync_WithGitNotAvailable_ReturnsErrors()
    {
        // Arrange
        _gitEngineMock.Setup(g => g.IsGitAvailableAsync()).ReturnsAsync(false);

        var config = CreateTestConfig(ProviderType.GitHub, ProviderType.GitLab);

        // Act
        var result = await _migrator.ValidateConfigurationAsync(config);

        // Assert
        result.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ValidateConfigurationAsync_WithValidConfig_ReturnsEmpty()
    {
        // Arrange
        var config = CreateTestConfig(ProviderType.GitHub, ProviderType.GitLab);

        // Act
        var result = await _migrator.ValidateConfigurationAsync(config);

        // Assert
        result.Should().BeEmpty();
    }
}
