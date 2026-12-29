using GameVault.Infrastructure.Detection;
using Xunit;

namespace GameVault.IntegrationTests.Infrastructure;

public class BundledDefinitionTests
{
    [Fact]
    public async Task NightreignMatchesTheGameRatherThanItsLauncher()
    {
        var catalog = new DefinitionCatalog(Path.Combine(AppContext.BaseDirectory, "definitions"));
        var game = Assert.Single(await catalog.ReadAsync(default), definition => definition.SteamAppId == 2622380);
        Assert.True(game.Matches(Path.Combine("Game", "NIGHTREIGN.EXE")));
        Assert.False(game.Matches("start_protected_game.exe"));
        Assert.False(game.Matches("me3-launcher.exe"));
        Assert.Equal("nightreign", game.GameId);
        Assert.Equal("ME3", game.Loader);
        Assert.False(game.SaveIsolation);
    }
}
