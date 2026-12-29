using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GameVault.Infrastructure.Persistence;

public sealed class AppSetting
{
    public required string Key { get; init; }
    public required string Value { get; set; }
}

public sealed class GameVaultDbContext(DbContextOptions<GameVaultDbContext> options) : DbContext(options)
{
    public DbSet<AppSetting> Settings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var settings = modelBuilder.Entity<AppSetting>();
        settings.ToTable("app_settings");
        settings.HasKey(s => s.Key);
        settings.Property(s => s.Key).HasColumnName("key");
        settings.Property(s => s.Value).HasColumnName("value");
    }
}

// Keep design-time migration generation independent of the desktop data directory.
internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<GameVaultDbContext>
{
    public GameVaultDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<GameVaultDbContext>().UseSqlite("Data Source=:memory:").Options);
}
