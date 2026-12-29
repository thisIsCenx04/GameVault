using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Detection;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public sealed class SteamScannerTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Steam fixture ");
    private SteamScanner Scanner() => new(new DefinitionCatalog(Path.Combine(AppContext.BaseDirectory, "definitions")));

    public void Dispose() => root.Delete(true);

    [Fact]
    public async Task ScansLibrariesAcrossDrivesAndSelectsNightreignGameExecutable()
    {
        var secondary = Path.Combine(root.FullName, "Library D");
        await WriteAsync(Path.Combine(root.FullName, "steamapps", "libraryfolders.vdf"), $$"""
            "libraryfolders"
            {
                "0" { "path" "{{Escape(root.FullName)}}" }
                "1" { "path" "{{Escape(secondary)}}" }
            }
            """);
        await AddManifestAsync(secondary, "2622380", "ELDEN RING NIGHTREIGN", "ELDEN RING NIGHTREIGN");
        var gameDirectory = Path.Combine(secondary, "steamapps", "common", "ELDEN RING NIGHTREIGN");
        var gameExe = Path.Combine(gameDirectory, "nightreign.exe");
        await WriteAsync(gameExe, "fixture");
        await WriteAsync(Path.Combine(gameDirectory, "me3-launcher.exe"), "fixture");

        var result = await Scanner().ScanAsync(root.FullName, default);

        var game = Assert.Single(result.Games);
        Assert.Equal("ELDEN RING NIGHTREIGN", game.Title);
        Assert.Equal(gameExe, game.ExecutablePath);
        Assert.Equal(2622380u, game.SteamAppId);
        Assert.Equal(0, result.Skipped);
    }

    [Fact]
    public async Task DetectsGenericInstallationWithSingleExecutable()
    {
        await SetupLibrariesAsync();
        await AddManifestAsync(root.FullName, "999", "Generic Demo", "Generic Demo");
        var executable = Path.Combine(root.FullName, "steamapps", "common", "Generic Demo", "demo.exe");
        await WriteAsync(executable, "fixture");

        var result = await Scanner().ScanAsync(root.FullName, default);

        var game = Assert.Single(result.Games);
        Assert.Equal("Generic Demo", game.Title);
        Assert.Equal(executable, game.ExecutablePath);
        Assert.Equal(999u, game.SteamAppId);
    }

    [Fact]
    public async Task SkipsManifestWhoseInstallDirectoryEscapesLibrary()
    {
        await SetupLibrariesAsync();
        await AddManifestAsync(root.FullName, "999", "Escaping Game", "../../outside");
        var result = await Scanner().ScanAsync(root.FullName, default);

        Assert.Empty(result.Games);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public async Task SkipsMalformedManifestAndCountsIt()
    {
        await SetupLibrariesAsync();
        await WriteAsync(Path.Combine(root.FullName, "steamapps", "appmanifest_123.acf"), "not vdf");

        var result = await Scanner().ScanAsync(root.FullName, default);

        Assert.Empty(result.Games);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public async Task DuplicateManifestsAndRepeatedScansReturnEachInstallationOnce()
    {
        var secondary = Path.Combine(root.FullName, "Library D");
        await WriteAsync(Path.Combine(root.FullName, "steamapps", "libraryfolders.vdf"), $$"""
            "libraryfolders"
            {
                "0" { "path" "{{Escape(root.FullName)}}" }
                "1" { "path" "{{Escape(secondary)}}" }
            }
            """);
        await AddManifestAsync(root.FullName, "999", "Generic Demo", "Generic Demo");
        await AddManifestAsync(secondary, "999", "Generic Demo", "Generic Demo");
        var executable = Path.Combine(root.FullName, "steamapps", "common", "Generic Demo", "demo.exe");
        await WriteAsync(executable, "fixture");
        await WriteAsync(Path.Combine(secondary, "steamapps", "common", "Generic Demo", "demo.exe"), "fixture");

        var scanner = Scanner();
        var first = await scanner.ScanAsync(root.FullName, default);
        var second = await scanner.ScanAsync(root.FullName, default);

        Assert.Single(first.Games);
        Assert.Single(second.Games);
        Assert.Equal(executable, Assert.Single(second.Games).ExecutablePath);
    }

    [Fact]
    public async Task HonorsCancellation()
    {
        await SetupLibrariesAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Scanner().ScanAsync(root.FullName, new CancellationToken(true)));
    }

    private async Task SetupLibrariesAsync() =>
        await WriteAsync(Path.Combine(root.FullName, "steamapps", "libraryfolders.vdf"), $$"""
            "libraryfolders"
            {
                "0" { "path" "{{Escape(root.FullName)}}" }
            }
            """);

    private async Task AddManifestAsync(string library, string appId, string name, string installDir)
    {
        await WriteAsync(Path.Combine(library, "steamapps", $"appmanifest_{appId}.acf"), $$"""
            "AppState"
            {
                "appid" "{{appId}}"
                "name" "{{name}}"
                "installdir" "{{installDir}}"
            }
            """);
    }

    private Task WriteAsync(string path, string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return File.WriteAllTextAsync(path, contents);
    }

    private static string Escape(string path) => path.Replace("\\", "\\\\", StringComparison.Ordinal);
}
