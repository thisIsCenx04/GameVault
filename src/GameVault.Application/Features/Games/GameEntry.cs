namespace GameVault.Application.Features.Games;

public sealed record GameEntry(Guid GameId, string Title, string ExecutablePath);

public interface IGameLibrary
{
    Task<IReadOnlyList<GameEntry>> ListAsync(CancellationToken token);
}
