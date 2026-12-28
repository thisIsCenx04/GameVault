using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace GameVault.Infrastructure.BackupServices;

public sealed record SaveBackup(Guid Id, string ArchiveHash, string ContentHash);
public sealed record PendingRestore(SaveBackup Previous, string TargetHash);

// Phase 0 only: one synthetic save in a dedicated workspace, never a game directory.
public sealed class SaveRecovery(string workspace, Func<bool> isGameRunning)
{
    private const string Entry = "save.bin";
    private readonly string root = Path.GetFullPath(workspace);
    private string Save => Path.Combine(root, Entry);
    private string Journal => Path.Combine(root, "restore.json");
    private string Archive(Guid id) => Path.Combine(root, $"{id:N}.zip");
    private string Temporary() => Path.Combine(root, $"{Guid.NewGuid():N}.tmp");

    public async Task<SaveBackup> BackupAsync(CancellationToken token = default)
    {
        var id = Guid.NewGuid();
        var temp = Temporary();
        await using var source = File.OpenRead(Save);
        var hash = await HashAsync(source, token);
        source.Position = 0;
        try
        {
            await using (var file = File.Open(temp, FileMode.CreateNew, FileAccess.Write))
            {
                using var zip = new ZipArchive(file, ZipArchiveMode.Create);
                await using var entry = zip.CreateEntry(Entry).Open();
                await source.CopyToAsync(entry, token);
            }
            await using var check = File.Open(temp, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var backup = new SaveBackup(id, await HashAsync(check, token), hash);
            check.Position = 0;
            using var archive = new ZipArchive(check, ZipArchiveMode.Read, leaveOpen: true);
            await using var payload = OpenPayload(archive);
            if (await HashAsync(payload, token) != hash)
                throw new InvalidDataException("Backup verification failed.");
            File.Move(temp, Archive(id));
            return backup;
        }
        finally { File.Delete(temp); }
    }

    public async Task<SaveBackup> RestoreAsync(SaveBackup backup, CancellationToken token = default)
    {
        EnsureStopped();
        if (File.Exists(Journal))
            throw new InvalidOperationException("Recover the pending restore first.");
        var stage = Temporary();
        var pending = Temporary();
        try
        {
            await StageAsync(backup, stage, token);
            var previous = await BackupAsync(token);
            var journal = new PendingRestore(previous, backup.ContentHash);
            await File.WriteAllTextAsync(pending, JsonSerializer.Serialize(journal), token);
            await VerifyAsync(Save, previous.ContentHash, token);
            EnsureStopped();
            token.ThrowIfCancellationRequested();
            File.Move(pending, Journal);
            try
            {
                File.Replace(stage, Save, null);
                await VerifyAsync(Save, backup.ContentHash, CancellationToken.None);
                File.Delete(Journal);
                return previous;
            }
            catch
            {
                await RecoverAsync(CancellationToken.None);
                throw;
            }
        }
        finally
        {
            File.Delete(pending);
            File.Delete(stage);
        }
    }

    public async Task RecoverAsync(CancellationToken token = default)
    {
        EnsureStopped();
        if (!File.Exists(Journal)) return;
        var pending = JsonSerializer.Deserialize<PendingRestore>(await File.ReadAllTextAsync(Journal, token));
        if (pending?.Previous is null)
            throw new InvalidDataException("Invalid restore journal.");
        var stage = Temporary();
        try
        {
            if (!File.Exists(Save) || await FileHashAsync(Save, token) != pending.Previous.ContentHash)
            {
                await StageAsync(pending.Previous, stage, token);
                if (File.Exists(Save))
                {
                    await VerifyAsync(Save, pending.TargetHash, token);
                    EnsureStopped();
                    File.Replace(stage, Save, null);
                }
                else
                {
                    EnsureStopped();
                    File.Move(stage, Save);
                }
            }
            await VerifyAsync(Save, pending.Previous.ContentHash, token);
            File.Delete(Journal);
        }
        finally { File.Delete(stage); }
    }

    private async Task StageAsync(SaveBackup backup, string stage, CancellationToken token)
    {
        await using var file = File.OpenRead(Archive(backup.Id));
        if (await HashAsync(file, token) != backup.ArchiveHash)
            throw new InvalidDataException("Archive checksum mismatch.");
        file.Position = 0;
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        await using var entry = OpenPayload(zip);
        await using (var output = File.Open(stage, FileMode.CreateNew, FileAccess.Write))
            await entry.CopyToAsync(output, token);
        await VerifyAsync(stage, backup.ContentHash, token);
    }

    private static Stream OpenPayload(ZipArchive zip) =>
        zip.Entries is [{ FullName: Entry } entry] ? entry.Open()
            : throw new InvalidDataException("Expected one save entry.");

    private void EnsureStopped()
    {
        if (isGameRunning()) throw new InvalidOperationException("Game is running.");
    }

    private static async Task VerifyAsync(string path, string expected, CancellationToken token)
    {
        if (await FileHashAsync(path, token) != expected)
            throw new InvalidDataException("Save checksum mismatch.");
    }

    private static async Task<string> FileHashAsync(string path, CancellationToken token)
    {
        await using var stream = File.OpenRead(path);
        return await HashAsync(stream, token);
    }

    private static async Task<string> HashAsync(Stream stream, CancellationToken token) =>
        Convert.ToHexString(await SHA256.HashDataAsync(stream, token));
}
