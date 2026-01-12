using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GitBridge.Core.Data;

/// <summary>
/// Design-time factory for creating DbContext instances during migrations.
/// </summary>
public class GitBridgeDbContextFactory : IDesignTimeDbContextFactory<GitBridgeDbContext>
{
    /// <inheritdoc/>
    public GitBridgeDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<GitBridgeDbContext>();
        var dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GitBridge", "gitbridge.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");

        return new GitBridgeDbContext(optionsBuilder.Options);
    }
}
