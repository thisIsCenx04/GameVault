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
        game.Property(g => g.Status).HasColumnName("status").HasDefaultValue("");
        game.Property(g => g.IsFavorite).HasColumnName("is_favorite").HasDefaultValue(false);
        game.Property(g => g.CoverPath).HasColumnName("cover_path").HasDefaultValue("");
        game.Property(g => g.BannerPath).HasColumnName("banner_path").HasDefaultValue("");
        game.Property(g => g.LogoPath).HasColumnName("logo_path").HasDefaultValue("");

        var platform = modelBuilder.Entity<PlatformRow>();
        platform.ToTable("platforms");
        platform.HasKey(p => p.Key);
        platform.Property(p => p.Key).HasColumnName("key");
        platform.Property(p => p.Name).HasColumnName("name");

        var genre = modelBuilder.Entity<GenreRow>();
        genre.ToTable("genres");
        genre.HasKey(g => g.Key);
        genre.Property(g => g.Key).HasColumnName("key");
        genre.Property(g => g.Name).HasColumnName("name");
        game.HasMany(g => g.Genres).WithMany().UsingEntity(
            "game_genres",
            right => right.HasOne(typeof(GenreRow)).WithMany().HasForeignKey("genre_key"),
            left => left.HasOne(typeof(GameRow)).WithMany().HasForeignKey("game_id"));

        var collection = modelBuilder.Entity<CollectionRow>();
        collection.ToTable("collections");
        collection.HasKey(c => c.Key);
        collection.Property(c => c.Key).HasColumnName("key");
        collection.Property(c => c.Name).HasColumnName("name");
        game.HasMany(g => g.Collections).WithMany().UsingEntity(
            "collection_games",
            right => right.HasOne(typeof(CollectionRow)).WithMany().HasForeignKey("collection_key"),
            left => left.HasOne(typeof(GameRow)).WithMany().HasForeignKey("game_id"));

        var installation = modelBuilder.Entity<InstallationRow>();
        installation.ToTable("game_installations");
        installation.Property(i => i.Id).HasColumnName("id");
        installation.Property(i => i.Directory).HasColumnName("directory");
        installation.Property(i => i.SteamAppId).HasColumnName("steam_app_id");
        installation.HasIndex(i => i.SteamAppId).IsUnique();
        installation.HasOne(i => i.Platform).WithMany().HasForeignKey("platform_key")
            .OnDelete(DeleteBehavior.Restrict);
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
