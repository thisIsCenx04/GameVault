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
            var entry = await library.AddAsync("  Trò chơi  ", Executable, default,
                " Steam ", " RPG, Soulslike, RPG ", " Playing ");
            Assert.NotNull(entry);
            Assert.Equal("Trò chơi", entry.Title);
            Assert.Equal(Executable, entry.ExecutablePath);
            Assert.Equal("Steam", entry.Platform);
            Assert.Equal(new[] { "RPG", "Soulslike" }, entry.Genres.Split(',').Select(value => value.Trim()).OrderBy(value => value));
            Assert.Equal("Playing", entry.Status);
        }
        await using var reopened = Services();
        await reopened.InitializeDatabaseAsync();
        var saved = Assert.Single(await reopened.GetRequiredService<IGameLibrary>().ListAsync(default));
        Assert.Equal(Executable, saved.ExecutablePath);
        Assert.Equal("Steam", saved.Platform);
        Assert.Equal(new[] { "RPG", "Soulslike" }, saved.Genres.Split(',').Select(value => value.Trim()).OrderBy(value => value));
        Assert.Equal("Playing", saved.Status);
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
        var original = (await library.AddAsync("Demo", Executable, default,
            "Steam", "RPG, Adventure", "Playing"))!;
        var edited = await library.UpdateAsync(original, "  Đã sửa  ", next, default,
            "GOG", "Action, RPG", "Paused");
        Assert.NotNull(edited);
        Assert.Equal(original.GameId, edited.GameId);
        Assert.Equal("Đã sửa", edited.Title);
        Assert.Equal(next, edited.ExecutablePath);
        Assert.Equal("GOG", edited.Platform);
        Assert.Equal(new[] { "Action", "RPG" }, edited.Genres.Split(',').Select(value => value.Trim()).OrderBy(value => value));
        Assert.Equal("Paused", edited.Status);
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.UpdateAsync(original, "Stale", Executable, default,
            "Xbox", "Corrupted", "Stale"));
        await using var reopened = Services();
        Assert.Equal(edited, Assert.Single(await reopened.GetRequiredService<IGameLibrary>().ListAsync(default)));
        Assert.Equal("old", await File.ReadAllTextAsync(Executable));
        Assert.Equal("new", await File.ReadAllTextAsync(next));
    }

    [Fact]
    public async Task FavoriteSurvivesRestartCanBeRemovedAndRejectsStaleOrCancelledChanges()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var original = (await library.AddAsync("Favorite Game", Executable, default))!;
        Assert.False(original.IsFavorite);
        await library.SetFavoriteAsync(original, true, default);
        var favorite = Assert.Single(await library.ListAsync(default));

        await Assert.ThrowsAsync<InvalidOperationException>(() => library.SetFavoriteAsync(original, false, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.SetFavoriteAsync(favorite, false, new(true)));
        Assert.True(Assert.Single(await library.ListAsync(default)).IsFavorite);

        await using var reopened = Services();
        await reopened.InitializeDatabaseAsync();
        var reopenedLibrary = reopened.GetRequiredService<IGameLibrary>();
        var saved = Assert.Single(await reopenedLibrary.ListAsync(default));
        Assert.True(saved.IsFavorite);
        var edited = await reopenedLibrary.UpdateAsync(saved, "Renamed", Executable, default, genres: "Adventure");
        Assert.NotNull(edited);
        Assert.True(edited.IsFavorite);
        await reopenedLibrary.SetFavoriteAsync(edited, false, default);
        Assert.False(Assert.Single(await reopenedLibrary.ListAsync(default)).IsFavorite);
    }

    [Fact]
    public async Task FavoriteCanBeChangedAfterExecutableIsRemoved()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var original = (await library.AddAsync("Favorite Game", Executable, default))!;
        File.Delete(Executable);

        var otherPath = Path.Combine(root.FullName, "another.exe");
        await File.WriteAllTextAsync(otherPath, "other");
        var other = await library.AddAsync(original.Title, otherPath, default);
        await library.SetFavoriteAsync(original, true, default);
        var games = await library.ListAsync(default);
        Assert.Equal(original with { IsFavorite = true }, Assert.Single(games, g => g.IsFavorite));
        Assert.Equal(other, Assert.Single(games, g => !g.IsFavorite));
        Assert.False(File.Exists(Executable));
    }

    [Fact]
    public async Task RepeatedImportLinksManualGameAndRelocatesMissingSteamExecutableWithoutLosingEdits()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var manual = (await library.AddAsync("Custom", Executable, default, collections: "Weekend"))!;
        await library.SetFavoriteAsync(manual, true, default);
        var detected = new DetectedGame("Original", Executable, 123);
        Assert.Equal(new ImportResult(0, 1, 0), await library.ImportAsync([detected, detected], default));
        Assert.Equal(new ImportResult(0, 0, 0), await library.ImportAsync([detected], default));
        var moved = Path.Combine(root.FullName, "Moved Game.exe");
        await File.WriteAllTextAsync(moved, "fixture");
        var next = detected with { ExecutablePath = moved };
        Assert.Equal(1, (await library.ImportAsync([next], default)).Skipped);
        File.Delete(Executable);
        Assert.Equal(1, (await library.ImportAsync([next], default)).Updated);
        Assert.Equal(manual with { IsFavorite = true, SteamAppId = 123, Platform = "Steam", ExecutablePath = moved },
            Assert.Single(await library.ListAsync(default)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => library.ImportAsync([next], new(true)));
        Assert.Equal(1, (await library.ImportAsync([detected], default)).Skipped);
    }

    [Fact]
    public async Task CollectionsRoundTripTrimDuplicatesAndRemainIndependentWhenEditedOrRemoved()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var secondPath = Path.Combine(root.FullName, "second.exe");
        await File.WriteAllTextAsync(Executable, "one");
        await File.WriteAllTextAsync(secondPath, "two");

        var first = (await library.AddAsync("Same Name", Executable, default, collections: " Favorites, RPG, Favorites "))!;
        var second = (await library.AddAsync("Same Name", secondPath, default, collections: "RPG, Backlog"))!;
        Assert.Equal("Favorites, RPG", first.Collections);

        await using var reopened = Services();
        await reopened.InitializeDatabaseAsync();
        var reopenedLibrary = reopened.GetRequiredService<IGameLibrary>();
        var savedFirst = (await reopenedLibrary.ListAsync(default)).Single(game => game.GameId == first.GameId);
        var savedSecond = (await reopenedLibrary.ListAsync(default)).Single(game => game.GameId == second.GameId);
        Assert.Equal(first.Collections, savedFirst.Collections);
        Assert.Equal(second.Collections, savedSecond.Collections);

        var edited = await reopenedLibrary.UpdateAsync(savedFirst, savedFirst.Title, savedFirst.ExecutablePath, default,
            collections: "Backlog, Favorites, Backlog");
        Assert.NotNull(edited);
        Assert.Equal("Backlog, Favorites", edited.Collections);
        Assert.Equal("Backlog, RPG", savedSecond.Collections);

        var removed = await reopenedLibrary.UpdateAsync(edited, edited.Title, edited.ExecutablePath, default,
            collections: "");
        Assert.NotNull(removed);
        Assert.Equal("", removed.Collections);
        Assert.Equal("Backlog, RPG", (await reopenedLibrary.ListAsync(default)).Single(game => game.GameId == second.GameId).Collections);
    }

    [Fact]
    public async Task ArtworkPathsPersistCanBePreservedReplacedAndUnlinkedWithoutDeletingFiles()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var cover = Path.Combine(root.FullName, "cover.png");
        var banner = Path.Combine(root.FullName, "banner.jpg");
        var logo = Path.Combine(root.FullName, "logo.jpeg");
        var replacement = Path.Combine(root.FullName, "replacement.jpg");
        foreach (var imagePath in new[] { cover, banner, logo, replacement })
            await File.WriteAllTextAsync(imagePath, "synthetic image fixture");

        var added = (await library.AddAsync("Artwork Game", Executable, default,
            coverPath: cover, bannerPath: banner, logoPath: logo))!;
        await using var reopened = Services();
        await reopened.InitializeDatabaseAsync();
        var reopenedLibrary = reopened.GetRequiredService<IGameLibrary>();
        var saved = Assert.Single(await reopenedLibrary.ListAsync(default));
        Assert.Equal(cover, saved.CoverPath);
        Assert.Equal(banner, saved.BannerPath);
        Assert.Equal(logo, saved.LogoPath);

        var preserved = await reopenedLibrary.UpdateAsync(saved, saved.Title, saved.ExecutablePath, default);
        Assert.NotNull(preserved);
        Assert.Equal(cover, preserved.CoverPath);
        Assert.Equal(banner, preserved.BannerPath);
        Assert.Equal(logo, preserved.LogoPath);

        var replaced = await reopenedLibrary.UpdateAsync(preserved, saved.Title, saved.ExecutablePath, default,
            coverPath: replacement, bannerPath: "", logoPath: null);
        Assert.NotNull(replaced);
        Assert.Equal(replacement, replaced.CoverPath);
        Assert.Equal("", replaced.BannerPath);
        Assert.Equal(logo, replaced.LogoPath);
        await Assert.ThrowsAsync<InvalidOperationException>(() => reopenedLibrary.UpdateAsync(saved, saved.Title, saved.ExecutablePath, default,
            coverPath: cover));

        Assert.Equal("synthetic image fixture", await File.ReadAllTextAsync(cover));
        Assert.Equal("synthetic image fixture", await File.ReadAllTextAsync(banner));
        Assert.Equal("synthetic image fixture", await File.ReadAllTextAsync(logo));
        Assert.Equal("synthetic image fixture", await File.ReadAllTextAsync(replacement));
    }

    [Fact]
    public async Task ArtworkPathsRejectInvalidLocalReferences()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        await File.WriteAllTextAsync(Executable, "fixture");
        var validImage = Path.Combine(root.FullName, "valid.png");
        await File.WriteAllTextAsync(validImage, "synthetic image fixture");

        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.AddAsync("Relative", Executable, default,
            coverPath: "relative.png"));
        await Assert.ThrowsAsync<FileNotFoundException>(() => library.AddAsync("Missing", Executable, default,
            coverPath: Path.Combine(root.FullName, "missing.png")));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.AddAsync("Wrong extension", Executable, default,
            coverPath: Path.Combine(root.FullName, "valid.gif")));
        var game = (await library.AddAsync("Valid", Executable, default, coverPath: validImage))!;
        await Assert.ThrowsAnyAsync<ArgumentException>(() => library.UpdateAsync(game, game.Title, game.ExecutablePath, default,
            bannerPath: "relative.jpg"));
        Assert.Equal(game, Assert.Single(await library.ListAsync(default)));
    }

    [Fact]
    public async Task NullMetadataUpdateKeepsExistingValuesAndSharedGenresStayIndependent()
    {
        await using var services = Services();
        await services.InitializeDatabaseAsync();
        var library = services.GetRequiredService<IGameLibrary>();
        var secondPath = Path.Combine(root.FullName, "second.exe");
        await File.WriteAllTextAsync(Executable, "one");
        await File.WriteAllTextAsync(secondPath, "two");

        var first = (await library.AddAsync("First", Executable, default,
            "Steam", "RPG, Shared Genre", "Playing"))!;
        var second = (await library.AddAsync("Second", secondPath, default,
            "GOG", "Shared Genre, Strategy", "Playing"))!;

        var updated = await library.UpdateAsync(first, "First Updated", Executable, default,
            platform: null, genres: null, status: null);
        Assert.NotNull(updated);
        Assert.Equal("Steam", updated.Platform);
        Assert.Equal("RPG, Shared Genre", updated.Genres);
        Assert.Equal("Playing", updated.Status);

        var changed = await library.UpdateAsync(updated, "First Updated", Executable, default,
            genres: "Action, RPG");
        Assert.NotNull(changed);
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.RemoveAsync(updated, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => library.UpdateAsync(updated, updated.Title, Executable, default));
        await library.RemoveAsync(changed, default);
        Assert.Equal("Shared Genre, Strategy", second.Genres);
        Assert.Equal(second, (await library.ListAsync(default)).Single(game => game.GameId == second.GameId));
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
