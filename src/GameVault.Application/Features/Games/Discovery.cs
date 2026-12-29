namespace GameVault.Application.Features.Games;

public sealed record DetectedGame(string Title, string ExecutablePath, uint SteamAppId = 0);
public sealed record ScanResult(IReadOnlyList<DetectedGame> Games, int Skipped);
public sealed record ImportResult(int Added, int Updated, int Skipped);

public interface ISteamScanner
{
    Task<ScanResult> ScanAsync(string? steamRoot, CancellationToken token);
}
