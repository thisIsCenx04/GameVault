using GameVault.Infrastructure.Detection;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public sealed class DefinitionCatalogTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Game definitions ");

    public void Dispose() => root.Delete(true);

    [Fact]
    public async Task ReadsCamelCaseDefinitionsAndDefaultsSaveIsolationToFalse()
    {
        await WriteAsync("nightreign.json", """
            {
              "id": "nightreign",
              "displayName": "Nightreign",
              "executables": ["nightreign.exe"],
              "loader": "me3",
              "gameId": "nightreign",
              "steamAppId": 2622380
            }
            """);

        var definitions = await new DefinitionCatalog(root.FullName).ReadAsync(default);

        var definition = Assert.Single(definitions);
        Assert.Equal("nightreign", definition.Id);
        Assert.Equal("Nightreign", definition.DisplayName);
        Assert.Equal(new[] { "nightreign.exe" }, definition.Executables);
        Assert.Equal("me3", definition.Loader);
        Assert.Equal("nightreign", definition.GameId);
        Assert.Equal((uint)2622380, definition.SteamAppId);
        Assert.False(definition.SaveIsolation);
        Assert.Equal(1, definition.SchemaVersion);
    }

    [Fact]
    public async Task EmptyDirectoryReturnsNoDefinitions()
    {
        Assert.Empty(await new DefinitionCatalog(root.FullName).ReadAsync(default));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"id\":\"bad\",\"displayName\":\"Bad\",\"executables\":[\"../game.exe\"],\"loader\":\"me3\",\"gameId\":\"bad\",\"steamAppId\":1}")]
    [InlineData("{\"id\":\"bad\",\"displayName\":\"Bad\",\"executables\":[\"C:\\\\game.exe\"],\"loader\":\"me3\",\"gameId\":\"bad\",\"steamAppId\":1}")]
    [InlineData("{\"id\":\"bad\",\"displayName\":\"Bad\",\"executables\":[\"game.exe\"],\"loader\":\"me3\",\"gameId\":\"bad\",\"steamAppId\":1,\"schemaVersion\":99}")]
    public async Task RejectsMalformedUnsafeOrUnsupportedDefinitions(string json)
    {
        await WriteAsync("invalid.json", json);

        await Assert.ThrowsAsync<InvalidDataException>(() => new DefinitionCatalog(root.FullName).ReadAsync(default));
    }

    [Fact]
    public async Task RejectsDuplicateSteamAppIdsAcrossDefinitions()
    {
        await WriteAsync("one.json", Json("one", "one.exe", 100));
        await WriteAsync("two.json", Json("two", "two.exe", 100));

        await Assert.ThrowsAsync<InvalidDataException>(() => new DefinitionCatalog(root.FullName).ReadAsync(default));
    }

    [Fact]
    public async Task RejectsDuplicateExecutablesAcrossDefinitions()
    {
        await WriteAsync("one.json", Json("one", "shared.exe", 100));
        await WriteAsync("two.json", Json("two", "shared.exe", 200));

        await Assert.ThrowsAsync<InvalidDataException>(() => new DefinitionCatalog(root.FullName).ReadAsync(default));
    }

    [Fact]
    public async Task HonorsCancellation()
    {
        await WriteAsync("one.json", Json("one", "one.exe", 100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new DefinitionCatalog(root.FullName).ReadAsync(new CancellationToken(true)));
    }

    private Task WriteAsync(string fileName, string contents) =>
        File.WriteAllTextAsync(Path.Combine(root.FullName, fileName), contents);

    private static string Json(string id, string executable, uint steamAppId) => $$"""
        {
          "id": "{{id}}",
          "displayName": "{{id}}",
          "executables": ["{{executable}}"],
          "loader": "me3",
          "gameId": "{{id}}",
          "steamAppId": {{steamAppId}}
        }
        """;
}
