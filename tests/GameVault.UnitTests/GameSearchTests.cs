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
}
