using GitBridge.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GitBridge.Core.Data;

/// <summary>
/// Entity Framework Core database context for GitBridge.
/// </summary>
public class GitBridgeDbContext : DbContext
{
    /// <summary>
    /// Gets or sets the provider configurations.
    /// </summary>
    public DbSet<ProviderConfigEntity> ProviderConfigs => Set<ProviderConfigEntity>();

    /// <summary>
    /// Gets or sets the authentication configurations.
    /// </summary>
    public DbSet<AuthConfigEntity> AuthConfigs => Set<AuthConfigEntity>();

    /// <summary>
    /// Gets or sets the migration history.
    /// </summary>
    public DbSet<MigrationHistoryEntity> MigrationHistory => Set<MigrationHistoryEntity>();

    /// <summary>
    /// Gets or sets the operation history.
    /// </summary>
    public DbSet<OperationHistoryEntity> OperationHistory => Set<OperationHistoryEntity>();

    /// <summary>
    /// Gets or sets the application settings.
    /// </summary>
    public DbSet<AppSettingsEntity> AppSettings => Set<AppSettingsEntity>();

    /// <summary>
    /// Gets or sets the secure tokens.
    /// </summary>
    public DbSet<SecureTokenEntity> SecureTokens => Set<SecureTokenEntity>();

    /// <summary>
    /// Initializes a new instance of the <see cref="GitBridgeDbContext"/> class.
    /// </summary>
    public GitBridgeDbContext(DbContextOptions<GitBridgeDbContext> options) : base(options)
    {
    }

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ProviderConfigEntity
        modelBuilder.Entity<ProviderConfigEntity>(entity =>
        {
            entity.ToTable("ProviderConfigs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.BaseUrl).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.ApiBaseUrl).HasMaxLength(2000);
            entity.Property(e => e.CustomHeadersJson).HasMaxLength(8000);
            entity.Property(e => e.CapabilitiesJson).HasMaxLength(8000);
            entity.HasIndex(e => e.ProviderType);
            entity.HasIndex(e => e.IsDefault);

            entity.HasOne(e => e.AuthConfig)
                .WithMany()
                .HasForeignKey(e => e.AuthConfigId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // AuthConfigEntity
        modelBuilder.Entity<AuthConfigEntity>(entity =>
        {
            entity.ToTable("AuthConfigs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.EnvironmentVariableName).HasMaxLength(200);
            entity.Property(e => e.TokenReferenceId).HasMaxLength(500);
            entity.Property(e => e.Username).HasMaxLength(200);
        });

        // MigrationHistoryEntity
        modelBuilder.Entity<MigrationHistoryEntity>(entity =>
        {
            entity.ToTable("MigrationHistory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SourceRepository).HasMaxLength(500).IsRequired();
            entity.Property(e => e.DestinationRepository).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ErrorMessage).HasMaxLength(4000);
            entity.Property(e => e.ErrorCode).HasMaxLength(100);
            entity.HasIndex(e => e.StartedAt);
            entity.HasIndex(e => e.Status);
        });

        // OperationHistoryEntity
        modelBuilder.Entity<OperationHistoryEntity>(entity =>
        {
            entity.ToTable("OperationHistory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RepositoryName).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceUrl).HasMaxLength(2000).IsRequired();
            entity.Property(e => e.DestinationUrl).HasMaxLength(2000);
            entity.Property(e => e.ErrorSummary).HasMaxLength(4000);
            entity.HasIndex(e => e.StartedAt);
            entity.HasIndex(e => e.MigrationResultId);
        });

        // AppSettingsEntity
        modelBuilder.Entity<AppSettingsEntity>(entity =>
        {
            entity.ToTable("AppSettings");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Theme).HasMaxLength(50).IsRequired();
            entity.Property(e => e.DefaultTempDirectory).HasMaxLength(1000);
        });

        // SecureTokenEntity
        modelBuilder.Entity<SecureTokenEntity>(entity =>
        {
            entity.ToTable("SecureTokens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(500);
            entity.Property(e => e.EncryptedToken).IsRequired();
        });
    }
}
