namespace GameVault.Application.Features.Games;

public static class GameSearch
{
    // A null facet accepts every value. An empty one selects unclassified entries.
    public static IReadOnlyList<GameEntry> Filter(IReadOnlyList<GameEntry> games, string? query,
        string? platform = null, string? genre = null, string? status = null)
    {
        var term = query?.Trim() ?? "";
        if (term.Length == 0 && platform is null && genre is null && status is null)
            return games;

        return games.Where(game =>
            game.Title.Contains(term, StringComparison.OrdinalIgnoreCase) &&
            (platform is null || game.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase)) &&
            (status is null || game.Status.Equals(status, StringComparison.OrdinalIgnoreCase)) &&
            (genre is null || game.Genres.Split(',', StringSplitOptions.TrimEntries)
                .Contains(genre, StringComparer.OrdinalIgnoreCase))).ToArray();
    }
}
