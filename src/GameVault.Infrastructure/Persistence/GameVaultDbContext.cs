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

        var game = modelBuilder.Entity<GameRow>();
        game.ToTable("games");
        game.Property(g => g.Id).HasColumnName("id");
        game.Property(g => g.Title).HasColumnName("title");

        var installation = modelBuilder.Entity<InstallationRow>();
        installation.ToTable("game_installations");
        installation.Property(i => i.Id).HasColumnName("id");
        installation.Property(i => i.Directory).HasColumnName("directory");
        installation.HasOne(i => i.Game).WithMany().HasForeignKey("game_id")
            .IsRequired().OnDelete(DeleteBehavior.Restrict);

        var executable = modelBuilder.Entity<ExecutableRow>();
        executable.ToTable("game_executables");
        executable.Property(e => e.Id).HasColumnName("id");
        executable.Property(e => e.Path).HasColumnName("path");
        executable.Property(e => e.PathKey).HasColumnName("path_key");
        executable.HasIndex(e => e.PathKey).IsUnique();
        executable.HasOne(e => e.Installation).WithMany().HasForeignKey("installation_id")
            .IsRequired().OnDelete(DeleteBehavior.Restrict);
    }
}

// Keep design-time migration generation independent of the desktop data directory.
internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<GameVaultDbContext>
{
    public GameVaultDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<GameVaultDbContext>().UseSqlite("Data Source=:memory:").Options);
}
