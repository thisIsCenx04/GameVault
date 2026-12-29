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
    public async Task EditKeepsIdentityAndFilesAndRejectsStaleChanges()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var next = Path.Combine(root.CreateSubdirectory("Bản mới").FullName, "new.exe");
        await File.WriteAllTextAsync(Executable, "old");
        await File.WriteAllTextAsync(next, "new");
        var original = (await library.AddAsync("Demo", Executable, default))!;
        var edited = await library.UpdateAsync(original, "  Đã sửa  ", next, default);
        Assert.Equal(new GameEntry(original.GameId, "Đã sửa", next), edited);
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.UpdateAsync(original, "Stale", Executable, default));
        await using var reopened = Services();
        Assert.Equal(edited, Assert.Single(await reopened.GetRequiredService<IGameLibrary>().ListAsync(default)));
        Assert.Equal("old", await File.ReadAllTextAsync(Executable));
        Assert.Equal("new", await File.ReadAllTextAsync(next));
    }

    [Fact]
    public async Task RejectedEditLeavesBothEntriesIntact()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var other = Path.Combine(root.FullName, "other.exe");
        await File.WriteAllTextAsync(Executable, "one");
        await File.WriteAllTextAsync(other, "two");
        var first = (await library.AddAsync("A", Executable, default))!;
        var second = await library.AddAsync("B", other, default);
        Assert.NotNull(second);
        Assert.Null(await library.UpdateAsync(first, "Duplicate", other, default));
        await Assert.ThrowsAsync<FileNotFoundException>(() => library.UpdateAsync(first, "Missing", other + ".exe", default));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.UpdateAsync(first, " ", Executable, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.UpdateAsync(first, "C", Executable, new(true)));
        Assert.Equal(new[] { first, second }, await library.ListAsync(default));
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
    public async Task RemoveOnlyDeletesSelectedMetadataAndAllowsAddingAgain()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var other = Path.Combine(root.FullName, "other.exe");
        await File.WriteAllTextAsync(Executable, "untouched");
        await File.WriteAllTextAsync(other, "other");
        var first = (await library.AddAsync("Demo", Executable, default))!;
        var second = await library.AddAsync("Demo", other, default);
        await library.RemoveAsync(first, default);
        await using var reopened = Services();
        Assert.Equal(second, Assert.Single(await reopened.GetRequiredService<IGameLibrary>().ListAsync(default)));
        Assert.Equal("untouched", await File.ReadAllTextAsync(Executable));
        Assert.Equal("other", await File.ReadAllTextAsync(other));
        await using var db = await services.GetRequiredService<IDbContextFactory<GameVaultDbContext>>().CreateDbContextAsync();
        Assert.Equal(1L, Assert.Single(await db.Database.SqlQueryRaw<long>("SELECT count(*) FROM games").ToListAsync()));
        Assert.Equal(1L, Assert.Single(await db.Database.SqlQueryRaw<long>("SELECT count(*) FROM game_installations").ToListAsync()));
        Assert.NotNull(await library.AddAsync("Demo", Executable, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.RemoveAsync(first, default));
        Assert.Equal(2, (await library.ListAsync(default)).Count);
    }

    [Fact]
    public async Task RemovedFileCanBeUnlinkedButCancelledOrStaleRequestsDoNothing()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var first = (await library.AddAsync("Original", Executable, default))!;
        File.Delete(Executable);
        var renamed = (await library.UpdateAsync(first, "Renamed", Executable, default))!;
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.RemoveAsync(first, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.RemoveAsync(renamed, new(true)));
        Assert.Equal(renamed, Assert.Single(await library.ListAsync(default)));
        await library.RemoveAsync(renamed, default);
        Assert.Empty(await library.ListAsync(default));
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
