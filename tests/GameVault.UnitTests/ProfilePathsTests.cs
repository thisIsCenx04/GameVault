using GameVault.Application.Features.Profiles;
using Xunit;

namespace GameVault.UnitTests;

public class ProfilePathsTests
{
    [Fact]
    public void RelativePathUsesProfileDirectory()
    {
        var root = Path.GetTempPath();
        var profile = Path.Combine(root, "profiles", "test.me3");
        Assert.Equal(Path.Combine(root, "mods", "Demo"),
            ProfilePaths.Resolve(profile, "../mods/Demo"));
    }

    [Fact]
    public void BlankEntryIsRejected() =>
        Assert.Throws<ArgumentException>(() => ProfilePaths.Resolve("demo.me3", " "));
}
