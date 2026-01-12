using FluentAssertions;
using GitBridge.Core.Abstractions;
using GitBridge.Core.Enums;
using GitBridge.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GitBridge.Tests.Services;

public class GitEngineTests
{
    private readonly Mock<ILogger<GitEngine>> _loggerMock;
    private readonly GitEngine _gitEngine;

    public GitEngineTests()
    {
        _loggerMock = new Mock<ILogger<GitEngine>>();
        _gitEngine = new GitEngine(_loggerMock.Object);
    }

    [Fact]
    public async Task IsGitAvailableAsync_WhenGitInstalled_ReturnsTrue()
    {
        // Act
        var result = await _gitEngine.IsGitAvailableAsync();

        // Assert
        // This test depends on git being installed on the test machine
        // In CI, git should be available
        result.Should().BeTrue();
    }

    [Fact]
    public async Task GetGitVersionAsync_WhenGitInstalled_ReturnsVersion()
    {
        // Act
        var version = await _gitEngine.GetGitVersionAsync();

        // Assert
        version.Should().NotBeNullOrEmpty();
        version.Should().Contain("git version");
    }

    [Fact]
    public async Task CloneAsync_WithInvalidUrl_ReturnsFailed()
    {
        // Arrange
        var sourceUrl = "https://invalid-url-that-does-not-exist.example.com/repo.git";
        var targetPath = Path.Combine(Path.GetTempPath(), $"test-clone-{Guid.NewGuid()}");

        try
        {
            // Act
            var result = await _gitEngine.CloneAsync(sourceUrl, targetPath, GitOperationMode.Clone);

            // Assert
            result.Success.Should().BeFalse();
            result.ExitCode.Should().NotBe(0);
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(targetPath))
            {
                Directory.Delete(targetPath, true);
            }
        }
    }

    [Fact]
    public async Task CloneAsync_WithCancellation_ReturnsCancelledResult()
    {
        // Arrange
        var sourceUrl = "https://github.com/torvalds/linux.git"; // Large repo
        var targetPath = Path.Combine(Path.GetTempPath(), $"test-clone-{Guid.NewGuid()}");
        var cts = new CancellationTokenSource();

        try
        {
            // Cancel immediately
            cts.Cancel();

            // Act
            var result = await _gitEngine.CloneAsync(sourceUrl, targetPath, GitOperationMode.Clone, cancellationToken: cts.Token);

            // Assert - when cancelled before starting, it returns a failure result
            result.Success.Should().BeFalse();
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(targetPath))
            {
                try { Directory.Delete(targetPath, true); } catch { }
            }
        }
    }

    [Fact]
    public async Task GetRepositorySizeAsync_WithExistingDirectory_ReturnsSize()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"test-size-{Guid.NewGuid()}");
        Directory.CreateDirectory(tempPath);

        // Create a test file
        var testFile = Path.Combine(tempPath, "test.txt");
        await File.WriteAllTextAsync(testFile, "Hello, World!");

        try
        {
            // Act
            var size = await _gitEngine.GetRepositorySizeAsync(tempPath);

            // Assert
            size.Should().BeGreaterThan(0);
        }
        finally
        {
            // Cleanup
            Directory.Delete(tempPath, true);
        }
    }
}
