using GitBridge.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace GitBridge.Core.Data.Entities;

/// <summary>
/// Entity for storing provider configuration.
/// </summary>
public class ProviderConfigEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ProviderType ProviderType { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string? ApiBaseUrl { get; set; }
    public string CustomHeadersJson { get; set; } = "{}";
    public Guid? AuthConfigId { get; set; }
    public string? CapabilitiesJson { get; set; }
    public bool IsDefault { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }

    public AuthConfigEntity? AuthConfig { get; set; }
}

/// <summary>
/// Entity for storing authentication configuration.
/// </summary>
public class AuthConfigEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public AuthenticationType AuthenticationType { get; set; }
    public TokenSource TokenSource { get; set; }
    public string? EnvironmentVariableName { get; set; }
    public string? TokenReferenceId { get; set; }
    public string? Username { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
}

/// <summary>
/// Entity for storing migration history.
/// </summary>
public class MigrationHistoryEntity
{
    public Guid Id { get; set; }
    public MigrationStatus Status { get; set; }
    public ProviderType SourceProviderType { get; set; }
    public ProviderType DestinationProviderType { get; set; }
    public string SourceRepository { get; set; } = string.Empty;
    public string DestinationRepository { get; set; } = string.Empty;
    public GitOperationMode OperationMode { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public long? RepositorySizeBytes { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
}

/// <summary>
/// Entity for storing operation history.
/// </summary>
public class OperationHistoryEntity
{
    public Guid Id { get; set; }
    public Guid? MigrationResultId { get; set; }
    public GitOperationMode OperationType { get; set; }
    public string RepositoryName { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string? DestinationUrl { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public bool IsSuccess { get; set; }
    public long? SizeBytes { get; set; }
    public string? ErrorSummary { get; set; }
    public int? ObjectsTransferred { get; set; }
    public int? BranchesTransferred { get; set; }
}

/// <summary>
/// Entity for storing application settings.
/// </summary>
public class AppSettingsEntity
{
    public Guid Id { get; set; }
    public string Theme { get; set; } = "System";
    public Guid? DefaultSourceProviderId { get; set; }
    public Guid? DefaultDestinationProviderId { get; set; }
    public string? DefaultTempDirectory { get; set; }
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
    public double? WindowX { get; set; }
    public double? WindowY { get; set; }
    public bool IsMaximized { get; set; }
    public bool ShowDetailedGitOutput { get; set; }
    public bool ConfirmBeforeMigration { get; set; }
    public bool AutoCleanupTempDirectories { get; set; }
    public int MaxConcurrentMigrations { get; set; }
    public int MaxHistoryEntries { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }
}

/// <summary>
/// Entity for storing encrypted tokens.
/// </summary>
public class SecureTokenEntity
{
    public string Id { get; set; } = string.Empty;
    public byte[] EncryptedToken { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastAccessedAt { get; set; }
}

/// <summary>
/// Entity for storing destination profiles for batch migrations.
/// </summary>
public class DestinationProfileEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ProviderType ProviderType { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string DestinationOwner { get; set; } = string.Empty;
    public string? DestinationPath { get; set; }
    public Guid? AuthConfigId { get; set; }
    public bool CreateIfNotExists { get; set; }
    public bool CreateAsPrivate { get; set; }
    public bool UseMirrorMode { get; set; }
    public string NamingPattern { get; set; } = "{name}";
    public bool IsDefault { get; set; }
    public bool IsEnabled { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ModifiedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }
    public int UsageCount { get; set; }

    public AuthConfigEntity? AuthConfig { get; set; }
}
