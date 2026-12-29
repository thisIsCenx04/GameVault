namespace GameVault.Application.Features.Games;

public sealed record GameEntry(
    Guid GameId,
    string Title,
    string ExecutablePath,
    string Platform = "",
    string Genres = "",
    string Status = "")
{
    public string FileName => Path.GetFileName(ExecutablePath);
}

public interface IGameLibrary
{
    Task<IReadOnlyList<GameEntry>> ListAsync(CancellationToken token);
    // A null result means the executable is already registered.
    Task<GameEntry?> AddAsync(string title, string executablePath, CancellationToken token,
        string? platform = null, string? genres = null, string? status = null);

    // Null metadata arguments preserve the current values.
    Task<GameEntry?> UpdateAsync(GameEntry original, string title, string executablePath, CancellationToken token,
        string? platform = null, string? genres = null, string? status = null);
    Task RemoveAsync(GameEntry original, CancellationToken token);
}
