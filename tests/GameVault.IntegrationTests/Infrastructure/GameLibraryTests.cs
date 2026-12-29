using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public sealed class GameLibraryTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Thư viện thử ");
    private string Executable => Path.Combine(root.FullName, "Mẫu 01.EXE");
    private ServiceProvider Services() => new ServiceCollection()
        .AddGameVaultDatabase(Path.Combine(root.FullName, "gamevault.db")).BuildServiceProvider();

    public void Dispose() => root.Delete(true);

    [Fact]
    public async Task ManualGameSurvivesRestartWithoutChangingTheExecutable()
    {
        await File.WriteAllTextAsync(Executable, "fixture");
        await using (var services = Services())
        {
            await services.InitializeDatabaseAsync();
            var library = services.GetRequiredService<IGameLibrary>();
            var entry = await library.AddAsync("  Trò chơi  ", Executable, default);
            Assert.NotNull(entry);
            Assert.Equal("Trò chơi", entry.Title);
            Assert.Equal(Executable, entry.ExecutablePath);
        }
        await using var reopened = Services();
        await reopened.InitializeDatabaseAsync();
        var saved = Assert.Single(await reopened.GetRequiredService<IGameLibrary>().ListAsync(default));
        Assert.Equal(Executable, saved.ExecutablePath);
        Assert.Equal("fixture", await File.ReadAllTextAsync(Executable));
    }

    [Fact]
    public async Task ConcurrentDuplicatePathsProduceOneInstallationAndNoOrphans()
    {
        await File.WriteAllTextAsync(Executable, "fixture");
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var alias = Path.Combine(root.FullName, ".", Path.GetFileName(Executable));
        var results = await Task.WhenAll(library.AddAsync("One", Executable, default),
            library.AddAsync("Two", alias, default));
        Assert.Single(results, entry => entry is not null);
        if (OperatingSystem.IsWindows())
            Assert.Null(await library.AddAsync("Three", Executable.ToUpperInvariant(), default));
        await using var db = await services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>().CreateDbContextAsync();
        Assert.Equal(1L, Assert.Single(await db.Database.SqlQueryRaw<long>("SELECT count(*) FROM games").ToListAsync()));
        Assert.Equal(1L, Assert.Single(await db.Database.SqlQueryRaw<long>("SELECT count(*) FROM game_installations").ToListAsync()));
        Assert.Single(await library.ListAsync(default));
    }

    [Fact]
    public async Task InvalidAndCancelledAddsLeaveLibraryEmpty()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.AddAsync(" ", Executable, default));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.AddAsync("Game", "relative.exe", default));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.AddAsync("Game", Executable + ".dll", default));
        await Assert.ThrowsAsync<FileNotFoundException>(() => library.AddAsync("Game", Executable, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.AddAsync("Game", Executable, new(true)));
        Assert.Empty(await library.ListAsync(default));
    }
}
