using GameVault.Application.Abstractions.Persistence;
using GameVault.Application.Features.Games;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameVault.Infrastructure.Persistence;

public static class GameVaultDatabase
{
    public static IServiceCollection AddGameVaultDatabase(this IServiceCollection services, string filePath)
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(filePath),
            ForeignKeys = true,
            Pooling = false
        };
        services.AddSingleton<IThemeStore, ThemeStore>();
        services.AddSingleton<IGameLibrary, GameLibrary>();
        return services.AddDbContextFactory<GameVaultDbContext>(options => options.UseSqlite(connection.ToString()));
    }

    // SQLite performs synchronous disk I/O even through its async API.
    public static Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken token = default) =>
        Task.Run(async () =>
        {
            var factory = services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>();
            await using var db = await factory.CreateDbContextAsync(token);
            var connection = (SqliteConnection)db.Database.GetDbConnection();
            var path = connection.DataSource;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var existing = File.Exists(path);
            var applied = (await db.Database.GetAppliedMigrationsAsync(token)).ToArray();
            var known = db.Database.GetMigrations().ToArray();
            if (!known.Take(applied.Length).SequenceEqual(applied))
                throw new InvalidDataException("Unsupported database migration history.");

            if (applied.Length == known.Length) return;
            if (existing) await BackupAsync(connection, token);
            token.ThrowIfCancellationRequested();
            await db.Database.MigrateAsync(token);
        }, token);

    private static async Task BackupAsync(SqliteConnection source, CancellationToken token)
    {
        var destination = $"{source.DataSource}.{Guid.NewGuid():N}.bak";
        var temporary = destination + ".tmp";
        try
        {
            await source.OpenAsync(token);
            await using (var backup = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = temporary, Pooling = false
            }.ToString()))
            {
                await backup.OpenAsync(token);
                source.BackupDatabase(backup);
                using var check = backup.CreateCommand();
                check.CommandText = "PRAGMA quick_check";
                if (await check.ExecuteScalarAsync(token) is not "ok")
                    throw new InvalidDataException("Database backup failed validation.");
            }
            File.Move(temporary, destination);
        }
        finally
        {
            await source.CloseAsync();
            File.Delete(temporary);
        }
    }
}
