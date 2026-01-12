using GitBridge.Core.Enums;
using GitBridge.Core.Models;

namespace GitBridge.Core.Abstractions;

/// <summary>
/// Defines the contract for a Git provider.
/// </summary>
public interface IGitProvider
{
    /// <summary>
    /// Gets the provider type.
    /// </summary>
    ProviderType ProviderType { get; }

    /// <summary>
    /// Gets the provider configuration.
    /// </summary>
    ProviderConfig Configuration { get; }

    /// <summary>
    /// Gets the provider capabilities.
    /// </summary>
    ProviderCapabilities Capabilities { get; }

    /// <summary>
    /// Validates the authentication configuration.
    /// </summary>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if authentication is valid.</returns>
    Task<bool> ValidateAuthenticationAsync(string? token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets repository information.
    /// </summary>
    /// <param name="owner">The repository owner.</param>
    /// <param name="name">The repository name.</param>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Repository information or null if not found.</returns>
    Task<RepositoryInfo?> GetRepositoryAsync(string owner, string name, string? token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists repositories for an owner/organization.
    /// </summary>
    /// <param name="owner">The repository owner.</param>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of repository information.</returns>
    Task<IReadOnlyList<RepositoryInfo>> ListRepositoriesAsync(string owner, string? token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new repository.
    /// </summary>
    /// <param name="owner">The repository owner.</param>
    /// <param name="name">The repository name.</param>
    /// <param name="description">The repository description.</param>
    /// <param name="isPrivate">Whether the repository should be private.</param>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Created repository information.</returns>
    Task<RepositoryInfo> CreateRepositoryAsync(
        string owner,
        string name,
        string? description,
        bool isPrivate,
        string? token,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a repository exists.
    /// </summary>
    /// <param name="owner">The repository owner.</param>
    /// <param name="name">The repository name.</param>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the repository exists.</returns>
    Task<bool> RepositoryExistsAsync(string owner, string name, string? token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the authenticated clone URL for a repository.
    /// </summary>
    /// <param name="repository">The repository information.</param>
    /// <param name="token">The authentication token.</param>
    /// <returns>The authenticated clone URL (token embedded for HTTPS).</returns>
    string GetAuthenticatedCloneUrl(RepositoryInfo repository, string? token);

    /// <summary>
    /// Refreshes the provider capabilities from the API.
    /// </summary>
    /// <param name="token">The authentication token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Updated capabilities.</returns>
    Task<ProviderCapabilities> RefreshCapabilitiesAsync(string? token, CancellationToken cancellationToken = default);
}
