using GitBridge.Core.Abstractions;
using GitBridge.Core.Data;
using GitBridge.Core.Data.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GitBridge.Core.Services;

/// <summary>
/// Secure token storage implementation using Data Protection API.
/// </summary>
public sealed class SecureTokenStorage : ISecureTokenStorage
{
    private const string Purpose = "GitBridge.TokenProtection.v1";

    private readonly GitBridgeDbContext _context;
    private readonly IDataProtector _protector;
    private readonly ILogger<SecureTokenStorage> _logger;

    public SecureTokenStorage(
        GitBridgeDbContext context,
        IDataProtectionProvider dataProtectionProvider,
        ILogger<SecureTokenStorage> logger)
    {
        _context = context;
        _protector = dataProtectionProvider.CreateProtector(Purpose);
        _logger = logger;
    }

    public async Task StoreTokenAsync(string tokenId, string token, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var encryptedToken = _protector.Protect(System.Text.Encoding.UTF8.GetBytes(token));

        var existingEntity = await _context.SecureTokens
            .FirstOrDefaultAsync(e => e.Id == tokenId, cancellationToken);

        if (existingEntity is not null)
        {
            existingEntity.EncryptedToken = encryptedToken;
            existingEntity.LastAccessedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            var entity = new SecureTokenEntity
            {
                Id = tokenId,
                EncryptedToken = encryptedToken,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _context.SecureTokens.Add(entity);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogDebug("Stored token: {TokenId}", SanitizeTokenId(tokenId));
    }

    public async Task<string?> GetTokenAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);

        var entity = await _context.SecureTokens
            .FirstOrDefaultAsync(e => e.Id == tokenId, cancellationToken);

        if (entity is null)
        {
            _logger.LogDebug("Token not found: {TokenId}", SanitizeTokenId(tokenId));
            return null;
        }

        try
        {
            var decryptedBytes = _protector.Unprotect(entity.EncryptedToken);
            entity.LastAccessedAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);

            return System.Text.Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt token: {TokenId}", SanitizeTokenId(tokenId));
            return null;
        }
    }

    public async Task<bool> DeleteTokenAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);

        var entity = await _context.SecureTokens
            .FirstOrDefaultAsync(e => e.Id == tokenId, cancellationToken);

        if (entity is null)
            return false;

        _context.SecureTokens.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogDebug("Deleted token: {TokenId}", SanitizeTokenId(tokenId));
        return true;
    }

    public async Task<bool> TokenExistsAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        return await _context.SecureTokens.AnyAsync(e => e.Id == tokenId, cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListTokenIdsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SecureTokens
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    private static string SanitizeTokenId(string tokenId)
    {
        // Only show first few characters for logging
        return tokenId.Length > 8 ? $"{tokenId[..8]}..." : tokenId;
    }
}
