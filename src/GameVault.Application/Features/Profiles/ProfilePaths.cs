namespace GameVault.Application.Features.Profiles;

public static class ProfilePaths
{
    public static string Resolve(string profilePath, string entryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(entryPath);
        var directory = Path.GetDirectoryName(Path.GetFullPath(profilePath))
            ?? throw new ArgumentException("Expected a profile file.", nameof(profilePath));
        return Path.GetFullPath(entryPath, directory);
    }
}
