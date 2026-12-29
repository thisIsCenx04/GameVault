namespace GameVault.Application.Features.Games;

public static class GameSearch
{
    public static IReadOnlyList<GameEntry> Filter(IReadOnlyList<GameEntry> games, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return games;
        }

        var searchTerm = query.Trim();
        return games.Where(game => game.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
}
