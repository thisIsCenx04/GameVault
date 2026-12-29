namespace GameVault.Application.Features.Games;

public sealed record GameDefinition(string Id, string DisplayName, string[] Executables, string Loader,
    string GameId, uint SteamAppId, bool SaveIsolation = false, int SchemaVersion = 1)
{
    public bool Matches(string executablePath) =>
        Executables.Contains(Path.GetFileName(executablePath), StringComparer.OrdinalIgnoreCase);
}

public interface IDefinitionCatalog
{
    Task<IReadOnlyList<GameDefinition>> ReadAsync(CancellationToken token);
}
