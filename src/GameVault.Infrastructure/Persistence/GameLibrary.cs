using GameVault.Application.Features.Games;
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
