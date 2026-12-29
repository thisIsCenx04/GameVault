using GameVault.Application.Features.Games;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameVault.Infrastructure.Persistence;

internal sealed class GameRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; set; }
}

internal sealed class InstallationRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required GameRow Game { get; init; }
    public required string Directory { get; set; }
}

internal sealed class ExecutableRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required InstallationRow Installation { get; init; }
    public required string Path { get; set; }
    public required string PathKey { get; set; }
}

internal sealed class GameLibrary(IDbContextFactory<GameVaultDbContext> factory) : IGameLibrary
{
    public Task<GameEntry?> AddAsync(string title, string executablePath, CancellationToken token) =>
        SaveAsync(null, title, executablePath, token);

    public Task<GameEntry?> UpdateAsync(GameEntry original, string title, string executablePath, CancellationToken token) =>
        SaveAsync(original, title, executablePath, token);

    private Task<GameEntry?> SaveAsync(GameEntry? original, string title, string executablePath, CancellationToken token) =>
        Task.Run<GameEntry?>(async () =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
            if (!Path.IsPathFullyQualified(executablePath) ||
                !Path.GetExtension(executablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Expected an absolute .exe path.", nameof(executablePath));

            var path = Path.GetFullPath(executablePath);
            if (path != original?.ExecutablePath && !File.Exists(path))
                throw new FileNotFoundException("Executable unavailable.");
            var key = path.ToUpperInvariant();
            var directory = Path.GetDirectoryName(path)!;
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            GameRow game;
            if (original is null)
            {
                game = new GameRow { Title = title.Trim() };
                db.Add(new ExecutableRow
                {
                    Installation = new InstallationRow { Game = game, Directory = directory },
                    Path = path, PathKey = key
                });
            }
            else
            {
                var row = await FindCurrentAsync(db, original, token);
                game = row.Installation.Game;
                game.Title = title.Trim();
                row.Installation.Directory = directory;
                row.Path = path;
                row.PathKey = key;
            }
            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
            {
                // SQLITE_CONSTRAINT_UNIQUE: another request may have registered the same path.
                if (await db.Set<ExecutableRow>().AnyAsync(e => e.PathKey == key, token))
                    return null;
                throw;
            }
            await transaction.CommitAsync(token);
            return new GameEntry(game.Id, game.Title, path);
        }, token);

    private static async Task<ExecutableRow> FindCurrentAsync(GameVaultDbContext db, GameEntry original, CancellationToken token) =>
        await db.Set<ExecutableRow>().Include(e => e.Installation).ThenInclude(i => i.Game)
            .SingleOrDefaultAsync(e => e.Installation.Game.Id == original.GameId &&
                e.Path == original.ExecutablePath && e.Installation.Game.Title == original.Title, token)
        ?? throw new InvalidOperationException("Library entry has changed.");

    public Task RemoveAsync(GameEntry original, CancellationToken token) =>
        Task.Run(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var row = await FindCurrentAsync(db, original, token);
            var installation = row.Installation;
            var game = installation.Game;
            db.Remove(row);
            if (!await db.Set<ExecutableRow>().AnyAsync(e => e.Installation.Id == installation.Id && e.Id != row.Id, token))
            {
                db.Remove(installation);
                if (!await db.Set<InstallationRow>().AnyAsync(i => i.Game.Id == game.Id && i.Id != installation.Id, token))
                    db.Remove(game);
            }
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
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
