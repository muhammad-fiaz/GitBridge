namespace GitBridge.Core.Abstractions;

/// <summary>
/// Defines the contract for secure token storage.
/// </summary>
public interface ISecureTokenStorage
{
    /// <summary>
    /// Stores a token securely.
    /// </summary>
    /// <param name="tokenId">The token identifier.</param>
    /// <param name="token">The token value.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task StoreTokenAsync(string tokenId, string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a token.
    /// </summary>
    /// <param name="tokenId">The token identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token value or null if not found.</returns>
    Task<string?> GetTokenAsync(string tokenId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a token.
    /// </summary>
    /// <param name="tokenId">The token identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the token was deleted.</returns>
    Task<bool> DeleteTokenAsync(string tokenId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a token exists.
    /// </summary>
    /// <param name="tokenId">The token identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the token exists.</returns>
    Task<bool> TokenExistsAsync(string tokenId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all stored token IDs.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of token IDs.</returns>
    Task<IReadOnlyList<string>> ListTokenIdsAsync(CancellationToken cancellationToken = default);
}
