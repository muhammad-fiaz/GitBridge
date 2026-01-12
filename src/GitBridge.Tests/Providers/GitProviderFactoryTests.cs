using FluentAssertions;
using GitBridge.Core.Enums;
using GitBridge.Core.Models;
using GitBridge.Core.Services.Providers;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GitBridge.Tests.Providers;

public class GitProviderFactoryTests
{
    private readonly Mock<IServiceProvider> _serviceProviderMock;
    private readonly Mock<ILogger<GitProviderFactory>> _loggerMock;
    private readonly GitProviderFactory _factory;

    public GitProviderFactoryTests()
    {
        _serviceProviderMock = new Mock<IServiceProvider>();
        _loggerMock = new Mock<ILogger<GitProviderFactory>>();

        // Setup service provider to return providers
        SetupProviders();

        _factory = new GitProviderFactory(_serviceProviderMock.Object, _loggerMock.Object);
    }

    private void SetupProviders()
    {
        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        httpClientFactoryMock.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(new HttpClient());

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(GitHubProvider)))
            .Returns(new GitHubProvider(
                new Mock<ILogger<GitHubProvider>>().Object,
                httpClientFactoryMock.Object));

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(GitLabProvider)))
            .Returns(new GitLabProvider(
                new Mock<ILogger<GitLabProvider>>().Object,
                httpClientFactoryMock.Object));

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(BitbucketProvider)))
            .Returns(new BitbucketProvider(
                new Mock<ILogger<BitbucketProvider>>().Object,
                httpClientFactoryMock.Object));

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(CodebergProvider)))
            .Returns(new CodebergProvider(
                new Mock<ILogger<CodebergProvider>>().Object,
                httpClientFactoryMock.Object));

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(LocalProvider)))
            .Returns(new LocalProvider(
                new Mock<ILogger<LocalProvider>>().Object,
                httpClientFactoryMock.Object));

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(CustomProvider)))
            .Returns(new CustomProvider(
                new Mock<ILogger<CustomProvider>>().Object,
                httpClientFactoryMock.Object));
    }

    [Fact]
    public void GetSupportedProviderTypes_ReturnsAllTypes()
    {
        // Act
        var types = _factory.GetSupportedProviderTypes();

        // Assert
        types.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(ProviderType.GitHub)]
    [InlineData(ProviderType.GitLab)]
    [InlineData(ProviderType.Bitbucket)]
    [InlineData(ProviderType.Codeberg)]
    [InlineData(ProviderType.Local)]
    [InlineData(ProviderType.Custom)]
    public void CreateDefaultProvider_WithValidType_ReturnsCorrectProvider(ProviderType type)
    {
        // Act
        var provider = _factory.CreateDefaultProvider(type);

        // Assert
        provider.Should().NotBeNull();
        provider.ProviderType.Should().Be(type);
    }

    [Theory]
    [InlineData(ProviderType.GitHub)]
    [InlineData(ProviderType.GitLab)]
    [InlineData(ProviderType.Bitbucket)]
    [InlineData(ProviderType.Codeberg)]
    [InlineData(ProviderType.Local)]
    [InlineData(ProviderType.Custom)]
    public void CreateProvider_WithValidConfig_ReturnsCorrectProvider(ProviderType type)
    {
        // Arrange
        var config = new ProviderConfig
        {
            Name = $"Test {type}",
            ProviderType = type,
            BaseUrl = type == ProviderType.Local ? "" : $"https://{type.ToString().ToLower()}.com"
        };

        // Act
        var provider = _factory.CreateProvider(config);

        // Assert
        provider.Should().NotBeNull();
        provider.ProviderType.Should().Be(type);
    }
}
