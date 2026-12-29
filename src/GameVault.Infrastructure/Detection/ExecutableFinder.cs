using GameVault.Application.Features.Games;

namespace GameVault.Infrastructure.Detection;

internal static class ExecutableFinder
{
    private static readonly string[] Helpers =
        ["launcher", "unins", "setup", "install", "crash", "reporter", "redist", "anticheat", "anti_cheat", "start_protected", "updater", "prereq"];

    internal static IEnumerable<string> Candidates(string directory, CancellationToken token)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = 12,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System,
            IgnoreInaccessible = true
        };
        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) yield break;
        foreach (var file in Directory.EnumerateFiles(directory, "*", options))
        {
            token.ThrowIfCancellationRequested();
            if (!Path.GetExtension(file).Equals(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            var name = Path.GetFileName(file);
            if (!Helpers.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase)))
                yield return file;
        }
    }

    internal static string? Find(string directory, GameDefinition? definition, CancellationToken token)
    {
        // Unknown titles are only linked when there is a single plausible executable.
        var matches = Candidates(directory, token).Where(path => definition is null || definition.Matches(path))
            .Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }
}
