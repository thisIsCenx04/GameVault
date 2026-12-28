using GameVault.Application.Features.Profiles;
using Tomlyn;
using Tomlyn.Model;
using Xunit;

namespace GameVault.IntegrationTests;

public class Me3ProfileFixtureTests
{
    private static readonly string Profiles = Path.Combine(AppContext.BaseDirectory, "Me3Profiles");

    [Fact]
    public async Task NightreignEntriesSurviveTomlRoundTrip()
    {
        var source = Path.Combine(Profiles, "nightreign.me3");
        var profile = TomlSerializer.Deserialize<TomlTable>(await File.ReadAllTextAsync(source));
        Assert.NotNull(profile);
        AssertEntries(profile);

        var copy = TomlSerializer.Deserialize<TomlTable>(TomlSerializer.Serialize(profile));
        Assert.NotNull(copy);
        AssertEntries(copy);

        void AssertEntries(TomlTable table)
        {
            Assert.Equal("v1", table["profileVersion"]);
            Assert.Equal("Thử nghiệm", table["fixtureLabel"]);
            Assert.Equal("nightreign", Assert.Single((TomlTableArray)table["supports"])["game"]);
            var package = Assert.Single((TomlTableArray)table["packages"]);
            Assert.Equal("demo", package["id"]);
            Assert.Equal(7L, package["fixturePriority"]);
            Assert.Equal("../mods/Gói mẫu 01", package["path"]);
            Assert.Equal(Path.Combine(AppContext.BaseDirectory, "mods", "Gói mẫu 01"),
                ProfilePaths.Resolve(source, (string)package["path"]));
            var native = Assert.Single((TomlTableArray)table["natives"]);
            Assert.Equal("natives/Example Plugin.dll", native["path"]);
        }
    }

    [Fact]
    public async Task UnterminatedPathIsRejected()
    {
        var text = await File.ReadAllTextAsync(Path.Combine(Profiles, "nightreign-invalid.me3"));
        Assert.Throws<TomlException>(() => TomlSerializer.Deserialize<TomlTable>(text));
    }
}
