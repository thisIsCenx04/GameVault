using System.Globalization;
using GameVault.Application.Features.Games;
using Microsoft.Win32;

namespace GameVault.Infrastructure.Detection;

public sealed class SteamScanner(IDefinitionCatalog catalog) : ISteamScanner
{
    public Task<ScanResult> ScanAsync(string? steamRoot, CancellationToken token) =>
        Task.Run(() => ScanCoreAsync(steamRoot, token), token);

    private async Task<ScanResult> ScanCoreAsync(string? steamRoot, CancellationToken token)
    {
        var root = steamRoot ?? FindSteamRoot();
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) ||
            !Directory.Exists(Path.Combine(root, "steamapps")))
            throw new DirectoryNotFoundException("Steam installation folder was not found.");

        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var definitions = (await catalog.ReadAsync(token)).Where(definition => definition.SteamAppId != 0)
            .ToDictionary(definition => definition.SteamAppId);
        var games = new List<DetectedGame>();
        var appIds = new HashSet<uint>();
        var executables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { root };
        var skipped = 0;

        try
        {
            var folders = await ReadLibraryFoldersAsync(root, token);
            if (folders is not null)
            {
                foreach (var (index, folder) in folders.Entries)
                {
                    token.ThrowIfCancellationRequested();
                    if (!uint.TryParse(index, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                        continue;

                    var path = folder.Children?.GetString("path") ?? folder.Text;
                    if (path is null || !Path.IsPathFullyQualified(path) ||
                        path.StartsWith(@"\\", StringComparison.Ordinal) || path.StartsWith("//", StringComparison.Ordinal))
                    {
                        skipped++;
                        continue;
                    }

                    try
                    {
                        libraries.Add(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)));
                    }
                    catch (Exception error) when (IsScanError(error))
                    {
                        skipped++;
                    }
                }
            }
        }
        catch (Exception error) when (IsScanError(error))
        {
            skipped++;
        }

        var orderedLibraries = libraries.OrderBy(library => !StringComparer.OrdinalIgnoreCase.Equals(library, root))
            .ThenBy(library => library, StringComparer.OrdinalIgnoreCase);
        foreach (var library in orderedLibraries)
        {
            token.ThrowIfCancellationRequested();
            var steamApps = Path.Combine(library, "steamapps");
            string[] manifests;
            try
            {
                manifests = Directory.GetFiles(steamApps, "appmanifest_*.acf");
            }
            catch (Exception error) when (IsScanError(error))
            {
                skipped++;
                continue;
            }

            foreach (var manifest in manifests.Order(StringComparer.OrdinalIgnoreCase))
            {
                token.ThrowIfCancellationRequested();
                DetectedGame? game;
                try
                {
                    game = await ReadGameAsync(manifest, steamApps, definitions, token);
                }
                catch (Exception error) when (IsScanError(error))
                {
                    skipped++;
                    continue;
                }

                if (game is null)
                {
                    skipped++;
                }
                else if (!appIds.Contains(game.SteamAppId) && !executables.Contains(game.ExecutablePath))
                {
                    appIds.Add(game.SteamAppId);
                    executables.Add(game.ExecutablePath);
                    games.Add(game);
                }
            }
        }

        return new ScanResult(games, skipped);
    }

    private static async Task<ValveKeyValues?> ReadLibraryFoldersAsync(string root, CancellationToken token)
    {
        var path = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        string text;
        try
        {
            text = await File.ReadAllTextAsync(path, token);
        }
        catch (IOException error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }

        return ValveKeyValues.Parse(text).GetObject("libraryfolders") ??
            throw new InvalidDataException("Steam library folders are invalid.");
    }

    private static async Task<DetectedGame?> ReadGameAsync(string manifest, string steamApps,
        Dictionary<uint, GameDefinition> definitions, CancellationToken token)
    {
        var text = await File.ReadAllTextAsync(manifest, token);
        var state = ValveKeyValues.Parse(text).GetObject("AppState");
        var title = state?.GetString("name");
        var installDirectory = state?.GetString("installdir");
        if (string.IsNullOrWhiteSpace(title) || !IsDirectoryName(installDirectory) ||
            !uint.TryParse(state?.GetString("appid"), NumberStyles.None, CultureInfo.InvariantCulture, out var appId) || appId == 0)
        {
            return null;
        }

        if (!Path.GetFileName(manifest).Equals($"appmanifest_{appId}.acf", StringComparison.OrdinalIgnoreCase))
            return null;
        var common = Path.Combine(steamApps, "common");
        var directory = Path.Combine(common, installDirectory!);
        if (!IsRealDirectory(common) || !IsRealDirectory(directory))
            return null;

        var executable = ExecutableFinder.Find(directory, definitions.GetValueOrDefault(appId), token);
        return executable is null ? null : new DetectedGame(title.Trim(), executable, appId);
    }

    private static bool IsDirectoryName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name[^1] != '.' && !char.IsWhiteSpace(name[^1]) &&
        name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) < 0 && !name.Any(char.IsControl);

    private static bool IsRealDirectory(string path) =>
        (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == FileAttributes.Directory;

    private static bool IsScanError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    private static string? FindSteamRoot()
    {
        if (!OperatingSystem.IsWindows())
            return null;

        using var currentUser = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        if (currentUser?.GetValue("SteamPath") is string steamPath && Directory.Exists(steamPath))
            return steamPath;

        if (currentUser?.GetValue("InstallPath") is string userPath && Directory.Exists(userPath))
            return userPath;

        foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
        {
            using var localMachine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var steam = localMachine.OpenSubKey(@"Software\Valve\Steam");
            if (steam?.GetValue("InstallPath") is string machinePath && Directory.Exists(machinePath))
                return machinePath;
        }

        return null;
    }
}
