using System.Text.Json;
using GameVault.Infrastructure.BackupServices;
using Xunit;

namespace GameVault.IntegrationTests;

public sealed class SaveRecoveryTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("Thử save ");
    private readonly byte[] original = [0, 255, 1, 7, 0];
    private readonly byte[] current = [5, 4, 3, 2, 1];
    private string Save => Path.Combine(root.FullName, "save.bin");
    private string Journal => Path.Combine(root.FullName, "restore.json");
    private SaveRecovery Vault => new(root.FullName, () => false);

    public void Dispose() => root.Delete(true);

    private async Task<SaveBackup> PrepareAsync()
    {
        await File.WriteAllBytesAsync(Save, original);
        var backup = await Vault.BackupAsync();
        await File.WriteAllBytesAsync(Save, current);
        return backup;
    }

    [Fact]
    public async Task RestoreReturnsVerifiedBackupOfPreviousBytes()
    {
        var backup = await PrepareAsync();
        var previous = await Vault.RestoreAsync(backup);
        Assert.Equal(original, await File.ReadAllBytesAsync(Save));
        await Vault.RestoreAsync(previous);
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.False(File.Exists(Journal));
        Assert.Empty(root.GetFiles("*.tmp"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DamagedBackupCannotReplaceSave(bool damageArchive)
    {
        var backup = await PrepareAsync();
        if (damageArchive)
            await File.AppendAllTextAsync(Assert.Single(root.GetFiles("*.zip")).FullName, "damage");
        else
            backup = backup with { ContentHash = "invalid" };
        await Assert.ThrowsAsync<InvalidDataException>(() => Vault.RestoreAsync(backup));
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.False(File.Exists(Journal));
        Assert.Empty(root.GetFiles("*.tmp"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GameRunningBeforeOrDuringRestoreBlocksReplacement(int runningAt)
    {
        var backup = await PrepareAsync();
        var checks = 0;
        var vault = new SaveRecovery(root.FullName, () => ++checks >= runningAt);
        await Assert.ThrowsAsync<InvalidOperationException>(() => vault.RestoreAsync(backup));
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RestartRollsBackInterruptedRestoreExactlyOnce(bool replaced)
    {
        var target = await PrepareAsync();
        var previous = await Vault.BackupAsync();
        await File.WriteAllTextAsync(Journal, JsonSerializer.Serialize(new PendingRestore(previous, target.ContentHash)));
        if (replaced) await File.WriteAllBytesAsync(Save, original);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Vault.RestoreAsync(target));
        await Vault.RecoverAsync();
        await Vault.RecoverAsync();
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public async Task LockedSavePreventsMandatoryBackupAndReplacement()
    {
        var target = await PrepareAsync();
        await using (File.Open(Save, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            await Assert.ThrowsAnyAsync<IOException>(() => Vault.RestoreAsync(target));
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.Single(root.GetFiles("*.zip"));
        Assert.Empty(root.GetFiles("*.tmp"));
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public async Task CancellationBeforeReplacementLeavesCurrentBytesIntact()
    {
        var target = await PrepareAsync();
        using var cancellation = new CancellationTokenSource();
        var checks = 0;
        var vault = new SaveRecovery(root.FullName, () =>
        {
            if (++checks == 2) cancellation.Cancel();
            return false;
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => vault.RestoreAsync(target, cancellation.Token));
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.Empty(root.GetFiles("*.tmp"));
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public async Task MissingSaveCanBeRecoveredOnlyAfterGameStops()
    {
        var target = await PrepareAsync();
        var previous = await Vault.BackupAsync();
        await File.WriteAllTextAsync(Journal, JsonSerializer.Serialize(new PendingRestore(previous, target.ContentHash)));
        File.Delete(Save);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new SaveRecovery(root.FullName, () => true).RecoverAsync());
        Assert.False(File.Exists(Save));
        Assert.True(File.Exists(Journal));
        await Vault.RecoverAsync();
        Assert.Equal(current, await File.ReadAllBytesAsync(Save));
        Assert.False(File.Exists(Journal));
    }

    [Fact]
    public async Task ExternalChangesAfterCrashKeepBothSaveAndJournal()
    {
        var target = await PrepareAsync();
        var previous = await Vault.BackupAsync();
        await File.WriteAllTextAsync(Journal, JsonSerializer.Serialize(new PendingRestore(previous, target.ContentHash)));
        await File.WriteAllTextAsync(Save, "new progress");
        await Assert.ThrowsAsync<InvalidDataException>(() => Vault.RecoverAsync());
        Assert.Equal("new progress", await File.ReadAllTextAsync(Save));
        Assert.True(File.Exists(Journal));
    }
}
