using System.Security.Cryptography;
using GameVault.Integrations.ME3.Generation;
using Tomlyn;
using Tomlyn.Model;
using Xunit;

namespace GameVault.IntegrationTests;

public sealed class Me3ProfileExporterTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("GameVault-");
    private readonly string source;
    private readonly string destination;

    public Me3ProfileExporterTests()
    {
        source = Path.Combine(root.CreateSubdirectory("Nguồn 01").FullName, "profile.me3");
        destination = Path.Combine(root.CreateSubdirectory("export/nested").FullName, "copy.me3");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Me3Profiles", "nightreign.me3"), source);
    }

    public void Dispose() => root.Delete(recursive: true);

    [Fact]
    public async Task ExportResolvesEveryEntryAndPreservesUnknownFieldsAndSource()
    {
        var absolute = Path.Combine(root.FullName, "Other Mod");
        await File.AppendAllTextAsync(source, $"""

            [[packages]]
            id = "other"
            path = '{absolute}'

            [extra]
            flags = [true, false]
            """);
        var before = SHA256.HashData(await File.ReadAllBytesAsync(source));

        await Me3ProfileExporter.ExportCopyAsync(source, destination);

        Assert.Equal(before, SHA256.HashData(await File.ReadAllBytesAsync(source)));
        var copy = TomlSerializer.Deserialize<TomlTable>(await File.ReadAllTextAsync(destination))!;
        Assert.Equal("v1", copy["profileVersion"]);
        Assert.Equal("Thử nghiệm", copy["fixtureLabel"]);
        Assert.Equal("nightreign", Assert.Single((TomlTableArray)copy["supports"])["game"]);
        var packages = (TomlTableArray)copy["packages"];
        Assert.Equal(2, packages.Count);
        Assert.Equal("demo", packages[0]["id"]);
        Assert.Equal(7L, packages[0]["fixturePriority"]);
        Assert.Equal(Path.Combine(root.FullName, "mods", "Gói mẫu 01"), packages[0]["path"]);
        Assert.Equal("other", packages[1]["id"]);
        Assert.Equal(absolute, packages[1]["path"]);
        var native = Assert.Single((TomlTableArray)copy["natives"]);
        Assert.Equal(Path.Combine(root.FullName, "Nguồn 01", "natives", "Example Plugin.dll"), native["path"]);
        Assert.Equal(new object[] { true, false }, (TomlArray)((TomlTable)copy["extra"])["flags"]);
    }

    [Theory]
    [InlineData("profileVersion = 'v2'")]
    [InlineData("profileVersion = 'v1'\n[[packages]]\npath = ' '")]
    [InlineData("profileVersion = 'v1'\n[[natives]]\npath = 42")]
    [InlineData("profileVersion = 'v1'\npackages = 'bad'")]
    [InlineData("profileVersion = 'v1'\n[[natives]]")]
    [InlineData("game = 'nightreign'")]
    [InlineData(null)]
    public async Task InvalidInputLeavesOnlyUnchangedSource(string? text)
    {
        text ??= await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Me3Profiles", "nightreign-invalid.me3"));
        await File.WriteAllTextAsync(source, text);
        await Assert.ThrowsAsync<InvalidDataException>(() => Me3ProfileExporter.ExportCopyAsync(source, destination));
        Assert.Equal(text, await File.ReadAllTextAsync(source));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(destination)!));
    }

    [Fact]
    public async Task InlineNativeUsesSourceDirectoryWithoutPackages()
    {
        await File.WriteAllTextAsync(source, "profileVersion = 'v1'\nnatives = [{ path = 'plugin.dll' }]");
        await Me3ProfileExporter.ExportCopyAsync(source, destination);
        var copy = TomlSerializer.Deserialize<TomlTable>(await File.ReadAllTextAsync(destination))!;
        var native = Assert.IsType<TomlTable>(Assert.Single((IEnumerable<object>)copy["natives"]));
        Assert.Equal(Path.Combine(root.FullName, "Nguồn 01", "plugin.dll"), native["path"]);
        Assert.False(copy.ContainsKey("packages"));
    }

    [Fact]
    public async Task SourceCannotBeItsOwnDestination()
    {
        var before = await File.ReadAllBytesAsync(source);
        await Assert.ThrowsAsync<IOException>(() => Me3ProfileExporter.ExportCopyAsync(source, source));
        Assert.Equal(before, await File.ReadAllBytesAsync(source));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(source)!));
    }

    [Fact]
    public async Task ExistingDestinationIsNeverReplaced()
    {
        await File.WriteAllTextAsync(destination, "original");
        await Assert.ThrowsAsync<IOException>(() => Me3ProfileExporter.ExportCopyAsync(source, destination));
        Assert.Equal("original", await File.ReadAllTextAsync(destination));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(destination)!));
    }

    [Fact]
    public async Task CancellationLeavesNoCopy()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Me3ProfileExporter.ExportCopyAsync(source, destination, new CancellationToken(true)));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(destination)!));
    }
}
