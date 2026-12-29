namespace GameVault.Application.Features.Games;

public sealed record GameEntry(Guid GameId, string Title, string ExecutablePath)
{
    public string FileName => Path.GetFileName(ExecutablePath);
}

public interface IGameLibrary
{
    Task<IReadOnlyList<GameEntry>> ListAsync(CancellationToken token);
    // A null result means the executable is already registered.
    Task<GameEntry?> AddAsync(string title, string executablePath, CancellationToken token);
    Task<GameEntry?> UpdateAsync(GameEntry original, string title, string executablePath, CancellationToken token);
    Task RemoveAsync(GameEntry original, CancellationToken token);
}
