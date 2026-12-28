using GameVault.Application.Features.Profiles;
using GameVault.Integrations.ME3.Launching;
using Xunit;

namespace GameVault.IntegrationTests;

public class Me3CommandTests
{
    [Fact]
    public void ResolvedProfileStaysOneArgumentWithoutStartingMe3()
    {
        var file = Path.Combine(Path.GetTempPath(), "profiles", "base.me3");
        var path = ProfilePaths.Resolve(file, "Thử nghiệm 01.me3");
        var command = Me3Command.Create("me3", path);
        Assert.False(command.UseShellExecute);
        Assert.Equal(new[] { "launch", "--profile", path }, command.ArgumentList.ToArray());
    }
}
