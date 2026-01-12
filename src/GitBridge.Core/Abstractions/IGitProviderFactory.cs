using GitBridge.Core.Enums;
using GitBridge.Core.Models;

namespace GitBridge.Core.Abstractions;

/// <summary>
/// Factory for creating Git providers.
/// </summary>
public interface IGitProviderFactory
{
    /// <summary>
    /// Creates a provider from a configuration.
    /// </summary>
    /// <param name="config">The provider configuration.</param>
    /// <returns>The Git provider instance.</returns>
    IGitProvider CreateProvider(ProviderConfig config);

    /// <summary>
    /// Creates a provider for the specified type with default configuration.
    /// </summary>
    /// <param name="providerType">The provider type.</param>
    /// <returns>The Git provider instance.</returns>
    IGitProvider CreateDefaultProvider(ProviderType providerType);

    /// <summary>
    /// Gets all registered provider types.
    /// </summary>
    /// <returns>List of provider types.</returns>
    IReadOnlyList<ProviderType> GetSupportedProviderTypes();
}
