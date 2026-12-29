using GameVault.Application.Features.Games;
using Xunit;

namespace GameVault.UnitTests;

public sealed class GameSearchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankQueryReturnsOriginalList(string? query)
    {
        IReadOnlyList<GameEntry> games =
        [
            new(Guid.NewGuid(), "Orchid Valley", @"C:\Games\orchid.exe"),
            new(Guid.NewGuid(), "Ashen Road", @"C:\Games\ashen.exe")
        ];

        var result = GameSearch.Filter(games, query);

        Assert.Same(games, result);
        Assert.Equal(games, result);
    }

    [Fact]
    public void TrimsQueryAndMatchesTitleWithoutCaseSensitivity()
    {
        var matching = new GameEntry(Guid.NewGuid(), "The Orchid Valley", @"C:\Games\one.exe");
        var games = new[]
        {
            matching,
            new GameEntry(Guid.NewGuid(), "Ashen Road", @"C:\Games\two.exe")
        };

        var result = GameSearch.Filter(games, "  ORCHID  ");

        Assert.Equal(new[] { matching }, result);
    }

    [Fact]
    public void PreservesAccentedCharactersWhileMatchingUnicodeCase()
    {
        var accented = new GameEntry(Guid.NewGuid(), "Élan for the Ages", @"C:\Games\elan.exe");
        var games = new[]
        {
            accented,
            new GameEntry(Guid.NewGuid(), "Elandra", @"C:\Games\elandra.exe")
        };

        Assert.Equal(new[] { accented }, GameSearch.Filter(games, "élan"));
        Assert.Equal(new[] { games[1] }, GameSearch.Filter(games, "elan"));
        Assert.Empty(GameSearch.Filter([], "élan"));
    }

    [Fact]
    public void KeepsSourceOrderAndAllEntriesWithDuplicateTitles()
    {
        var first = new GameEntry(Guid.NewGuid(), "Nightreign", @"C:\Games\one.exe");
        var other = new GameEntry(Guid.NewGuid(), "Another Game", @"C:\Games\two.exe");
        var second = new GameEntry(Guid.NewGuid(), "Nightreign", @"C:\Games\three.exe");
        var games = new[] { first, other, second };

        var result = GameSearch.Filter(games, "night");

        Assert.Equal(new[] { first, second }, result);
        Assert.Equal(new[] { first, other, second }, games);
    }

    [Fact]
    public void SearchesOnlyTitleAndReturnsNoMatchesWhenQueryOccursOnlyInPath()
    {
        var game = new GameEntry(Guid.NewGuid(), "Quiet Harbor", @"C:\Games\nightreign.exe");

        Assert.Empty(GameSearch.Filter(new[] { game }, "nightreign"));
    }

    [Fact]
    public void AppliesPlatformGenreAndStatusFiltersTogether()
    {
        var matching = Entry("Nightreign", platform: "Steam", genres: "Action, RPG", status: "Playing");
        var games = new[]
        {
            matching,
            Entry("Nightreign", platform: "GOG", genres: "Action, RPG", status: "Playing"),
            Entry("Nightreign", platform: "Steam", genres: "Action", status: "Playing"),
            Entry("Nightreign", platform: "Steam", genres: "Action, RPG", status: "Paused")
        };

        var result = GameSearch.Filter(games, "NIGHT", "steam", "rpg", "playing");

        Assert.Equal(new[] { matching }, result);
    }

    [Fact]
    public void EmptyFilterValuesSelectEntriesMissingThatMetadata()
    {
        var missingAll = Entry("Unknown Game");
        var withPlatform = Entry("Known Platform", platform: "Steam");
        var games = new[] { missingAll, withPlatform };

        Assert.Equal(new[] { missingAll }, GameSearch.Filter(games, null, "", "", ""));
        Assert.Equal(new[] { withPlatform }, GameSearch.Filter(games, null, "steam"));
        Assert.Equal(games, GameSearch.Filter(games, null));
    }

    [Fact]
    public void GenreFilterMatchesWholeCsvItemsRatherThanSubstrings()
    {
        var exact = Entry("Exact", genres: "Action RPG, Adventure");
        var partial = Entry("Partial", genres: "Action, Adventure");

        Assert.Equal(new[] { partial }, GameSearch.Filter(new[] { exact, partial }, null, genre: "action"));
        Assert.Equal(new[] { exact }, GameSearch.Filter(new[] { exact, partial }, null, genre: "action rpg"));
    }

    [Fact]
    public void FavoritesOnlyCombinesWithOtherFiltersAndKeepsDuplicateTitles()
    {
        var favorite = Entry("Nightreign", platform: "Steam", genres: "Action, RPG", status: "Installed", isFavorite: true);
        var notFavorite = Entry("Nightreign", platform: "Steam", genres: "Action, RPG", status: "Installed");
        var otherPlatform = Entry("Nightreign", platform: "GOG", genres: "Action, RPG", status: "Installed", isFavorite: true);

        Assert.Equal(new[] { favorite }, GameSearch.Filter(
            new[] { favorite, notFavorite, otherPlatform }, "night", "steam", "rpg", "installed", favoritesOnly: true));
        Assert.Equal(new[] { favorite, notFavorite }, GameSearch.Filter(
            new[] { favorite, notFavorite, otherPlatform }, "night", "steam", "rpg", "installed"));
    }

    [Fact]
    public void CollectionFilterMatchesExactCsvItemAndCombinesWithOtherFilters()
    {
        var matching = Entry("Nightreign", platform: "Steam", collections: "Favorites, Soulslike");
        var substring = Entry("Nightreign", platform: "Steam", collections: "Favorites Plus");
        var otherPlatform = Entry("Nightreign", platform: "GOG", collections: "Favorites");

        Assert.Equal(new[] { matching }, GameSearch.Filter(
            new[] { matching, substring, otherPlatform }, "night", platform: "steam", collection: "favorites"));
        Assert.Empty(GameSearch.Filter(new[] { matching }, null, collection: "Favorites Plus"));
    }

    private static GameEntry Entry(
        string title,
        string path = @"C:\Games\game.exe",
        string platform = "",
        string genres = "",
        string status = "",
        bool isFavorite = false,
        string collections = "") =>
        new(Guid.NewGuid(), title, path, platform, genres, status, isFavorite, collections);
}
