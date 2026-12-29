using GameVault.Application.Abstractions.Persistence;
using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public sealed class DatabaseTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Dữ liệu thử ");
    private string FilePath => Path.Combine(root.FullName, "Database", "gamevault.db");
    public void Dispose() => root.Delete(true);

    private ServiceProvider BuildServices() =>
        new ServiceCollection().AddGameVaultDatabase(FilePath).BuildServiceProvider();

    [Fact]
    public async Task LibraryMigrationPreservesP1ThemeAndListsLinkedExecutables()
    {
        root.CreateSubdirectory("Database");
        await using var services = BuildServices();
        var factory = services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>();
        await using (var old = await factory.CreateDbContextAsync())
        {
            await old.GetService<IMigrator>().MigrateAsync("20261229011507_InitialSettings");
            await old.Database.ExecuteSqlRawAsync("UPDATE app_settings SET value = 'light' WHERE key = 'theme'");
        }
        await services.InitializeDatabaseAsync();
        Assert.True(await services.GetRequiredService<IThemeStore>().IsLightAsync(default));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!, "*.bak"));
        var library = services.GetRequiredService<IGameLibrary>();
        Assert.Empty(await library.ListAsync(default));

        await using var db = await factory.CreateDbContextAsync();
        var game = Guid.NewGuid();
        var installation = Guid.NewGuid();
        var file = Path.Combine(root.FullName, "Game mẫu.exe");
        await db.Database.ExecuteSqlAsync($"INSERT INTO games (id,title) VALUES ({game},'Game mẫu')");
        await db.Database.ExecuteSqlAsync($"INSERT INTO game_installations (id,game_id,directory) VALUES ({installation},{game},{root.FullName})");
        await db.Database.ExecuteSqlAsync($"INSERT INTO game_executables (id,installation_id,path,path_key) VALUES ({Guid.NewGuid()},{installation},{file},{file.ToUpperInvariant()})");
        Assert.Equal(new GameEntry(game, "Game mẫu", file), Assert.Single(await library.ListAsync(default)));
    }

    [Theory]
    [InlineData("20261229013751_GameLibrary")]
    [InlineData("20261229022508_LibraryFilters")]
    [InlineData("20261229074133_GameFavorites")]
    [InlineData("20261229074942_GameCollections")]
    [InlineData("20261229075240_GameArtwork")]
    public async Task LibraryUpgradeKeepsExistingInstallationAndBacksUpOldDatabase(string migration)
    {
        root.CreateSubdirectory("Database");
        await using var services = BuildServices();
        var factory = services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>();
        var game = Guid.NewGuid();
        var installation = Guid.NewGuid();
        var file = Path.Combine(root.FullName, "Game cũ.exe");
        await using (var old = await factory.CreateDbContextAsync())
        {
            await old.GetService<IMigrator>().MigrateAsync(migration);
            await old.Database.ExecuteSqlAsync($"INSERT INTO games (id,title) VALUES ({game},'Demo')");
            await old.Database.ExecuteSqlAsync($"INSERT INTO game_installations (id,game_id,directory) VALUES ({installation},{game},{root.FullName})");
            await old.Database.ExecuteSqlAsync($"INSERT INTO game_executables (id,installation_id,path,path_key) VALUES ({Guid.NewGuid()},{installation},{file},{file.ToUpperInvariant()})");
        }
        await services.InitializeDatabaseAsync();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        Assert.Equal(new GameEntry(game, "Demo", file), Assert.Single(await library.ListAsync(default)));
        var backup = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!, "*.bak"));
        await using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            { DataSource = backup, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT path FROM game_executables";
        Assert.Equal(file, await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task ThemeStoreUsesDefaultAndPersistsOnlySuccessfulChanges()
    {
        await using var services = BuildServices();
        await services.InitializeDatabaseAsync();
        var store = services.GetRequiredService<IThemeStore>();
        Assert.False(await store.IsLightAsync(default));
        await store.SetLightAsync(true, default);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SetLightAsync(false, new(true)));
        await using var reopened = BuildServices();
        var reader = reopened.GetRequiredService<IThemeStore>();
        Assert.True(await reader.IsLightAsync(default));
        await reader.SetLightAsync(false, default);
        Assert.False(await store.IsLightAsync(default));
    }

    [Fact]
    public async Task NewDatabaseKeepsSettingsAcrossRestarts()
    {
        await using (var services = BuildServices())
        {
            await services.InitializeDatabaseAsync();
            var factory = services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>();
            await using var db = await factory.CreateDbContextAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
            var foreignKeys = await db.Database.SqlQueryRaw<long>("PRAGMA foreign_keys").ToListAsync();
            Assert.Equal(1L, Assert.Single(foreignKeys));
            var theme = await db.Settings.SingleAsync(s => s.Key == "theme");
            Assert.Equal("dark", theme.Value);
            theme.Value = "light";
            await db.SaveChangesAsync();
        }

        await using var restarted = BuildServices();
        await restarted.InitializeDatabaseAsync();
        var newFactory = restarted.GetRequiredService<IDbContextFactory<GameVaultDbContext>>();
        await using var reopened = await newFactory.CreateDbContextAsync();
        Assert.Equal("light", (await reopened.Settings.SingleAsync(s => s.Key == "theme")).Value);
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(FilePath)!, "*.bak"));
    }

    [Fact]
    public async Task UpgradePreservesExistingRowsAndMakesReadableSnapshot()
    {
        root.CreateSubdirectory("Database");
        await using (var old = await OpenAsync(FilePath))
        {
            using var command = old.CreateCommand();
            command.CommandText = "CREATE TABLE legacy (value TEXT); INSERT INTO legacy VALUES ('Dữ liệu cũ');";
            await command.ExecuteNonQueryAsync();
        }
        await using var services = BuildServices();
        await services.InitializeDatabaseAsync();
        await services.InitializeDatabaseAsync();
        var backup = Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!, "*.bak"));
        foreach (var path in new[] { backup, FilePath })
        {
            await using var database = await OpenAsync(path);
            using var command = database.CreateCommand();
            command.CommandText = "SELECT value FROM legacy";
            Assert.Equal("Dữ liệu cũ", await command.ExecuteScalarAsync());
            command.CommandText = "SELECT count(*) FROM sqlite_master WHERE name = 'app_settings'";
            Assert.Equal(path == backup ? 0L : 1L, await command.ExecuteScalarAsync());
        }
    }

    [Fact]
    public async Task ConflictingTableKeepsOriginalDataAndBackup()
    {
        root.CreateSubdirectory("Database");
        await using var database = await OpenAsync(FilePath);
        using var command = database.CreateCommand();
        command.CommandText = "CREATE TABLE app_settings (name TEXT); INSERT INTO app_settings VALUES ('original');";
        await command.ExecuteNonQueryAsync();
        await using var services = BuildServices();
        await Assert.ThrowsAsync<SqliteException>(() => services.InitializeDatabaseAsync());
        command.CommandText = "SELECT name FROM app_settings";
        Assert.Equal("original", await command.ExecuteScalarAsync());
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath)!, "*.bak"));
    }

    [Fact]
    public async Task UnknownMigrationStopsStartupWithoutDowngrading()
    {
        await using var services = BuildServices();
        await services.InitializeDatabaseAsync();
        await using var connection = await OpenAsync(FilePath);
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO __EFMigrationsHistory VALUES ('99999999999999_Future', '99.0.0')";
        await command.ExecuteNonQueryAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => services.InitializeDatabaseAsync());
        command.CommandText = "SELECT ProductVersion FROM __EFMigrationsHistory WHERE MigrationId = '99999999999999_Future'";
        Assert.Equal("99.0.0", await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task InvalidDatabaseFailsWithoutReplacingTheFile()
    {
        root.CreateSubdirectory("Database");
        await File.WriteAllTextAsync(FilePath, "not a database");
        await using var services = BuildServices();
        await Assert.ThrowsAsync<SqliteException>(() => services.InitializeDatabaseAsync());
        Assert.Equal("not a database", await File.ReadAllTextAsync(FilePath));
    }

    [Fact]
    public async Task CancellationBeforeStartupDoesNotCreateDatabase()
    {
        await using var services = BuildServices();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            services.InitializeDatabaseAsync(new CancellationToken(true)));
        Assert.False(File.Exists(FilePath));
    }

    private static async Task<SqliteConnection> OpenAsync(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path, Pooling = false
        }.ToString());
        await connection.OpenAsync();
        return connection;
    }
}
