using GameVault.Application.Features.Games;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameVault.Infrastructure.Persistence;

internal sealed class GameRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; init; }
}

internal sealed class InstallationRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required GameRow Game { get; init; }
    public required string Directory { get; init; }
}

internal sealed class ExecutableRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required InstallationRow Installation { get; init; }
    public required string Path { get; init; }
    public required string PathKey { get; init; }
}

internal sealed class GameLibrary(IDbContextFactory<GameVaultDbContext> factory) : IGameLibrary
{
    public Task<GameEntry?> AddAsync(string title, string executablePath, CancellationToken token) =>
        Task.Run<GameEntry?>(async () =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
            if (!Path.IsPathFullyQualified(executablePath) ||
                !Path.GetExtension(executablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Expected an absolute .exe path.", nameof(executablePath));

            var path = Path.GetFullPath(executablePath);
            if (!File.Exists(path)) throw new FileNotFoundException("Executable unavailable.");
            var game = new GameRow { Title = title.Trim() };
            var row = new ExecutableRow
            {
                Installation = new InstallationRow { Game = game, Directory = Path.GetDirectoryName(path)! },
                Path = path,
                PathKey = path.ToUpperInvariant()
            };
            await using var db = await factory.CreateDbContextAsync(token);
            db.Add(row);
            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
            {
                // SQLITE_CONSTRAINT_UNIQUE: another request may have registered the same path.
                if (await db.Set<ExecutableRow>().AnyAsync(e => e.PathKey == row.PathKey, token))
                    return null;
                throw;
            }
            return new GameEntry(game.Id, game.Title, path);
        }, token);

    public Task<IReadOnlyList<GameEntry>> ListAsync(CancellationToken token) =>
        Task.Run<IReadOnlyList<GameEntry>>(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            return await db.Set<ExecutableRow>()
                .OrderBy(e => e.Installation.Game.Title).ThenBy(e => e.PathKey)
                .Select(e => new GameEntry(e.Installation.Game.Id, e.Installation.Game.Title, e.Path))
                .ToListAsync(token);
        }, token);
}
