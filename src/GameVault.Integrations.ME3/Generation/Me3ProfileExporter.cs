using System.Text;
using GameVault.Application.Features.Profiles;
using Tomlyn;
using Tomlyn.Model;

namespace GameVault.Integrations.ME3.Generation;

public static class Me3ProfileExporter
{
    public static async Task ExportCopyAsync(string source, string destination,
        CancellationToken cancellationToken = default)
    {
        source = Path.GetFullPath(source);
        destination = Path.GetFullPath(destination);
        var profile = await ReadAsync(source, cancellationToken);
        ResolvePaths(profile, "packages", source);
        ResolvePaths(profile, "natives", source);

        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, Path.GetRandomFileName());
        var content = Encoding.UTF8.GetBytes(TomlSerializer.Serialize(profile));
        var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 4096, useAsync: true);
        try
        {
            await using (stream)
                await stream.WriteAsync(content, cancellationToken);

            var copy = await ReadAsync(temporary, cancellationToken);
            if (!Equivalent(profile, copy))
                throw new InvalidDataException("Profile data changed during serialization.");

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination);
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }

    private static async Task<TomlTable> ReadAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var text = await File.ReadAllTextAsync(path, new UTF8Encoding(false, true), cancellationToken);
            var profile = TomlSerializer.Deserialize<TomlTable>(text);
            if (profile is null || !profile.TryGetValue("profileVersion", out var version) || version is not "v1")
                throw new InvalidDataException("Expected ME3 profileVersion v1.");
            return profile;
        }
        catch (Exception ex) when (ex is TomlException or DecoderFallbackException)
        {
            throw new InvalidDataException("Invalid ME3 TOML profile.", ex);
        }
    }

    private static void ResolvePaths(TomlTable profile, string key, string source)
    {
        if (!profile.TryGetValue(key, out var value))
            return;
        if (value is not IEnumerable<object> entries)
            throw new InvalidDataException($"Expected an array of {key}.");

        foreach (var item in entries)
        {
            if (item is not TomlTable entry || !entry.TryGetValue("path", out var field)
                || field is not string path || string.IsNullOrWhiteSpace(path)
                || path.Contains('\0') || (Path.IsPathRooted(path) && !Path.IsPathFullyQualified(path)))
                throw new InvalidDataException($"Invalid {key} path.");
            entry["path"] = ProfilePaths.Resolve(source, path);
        }
    }

    private static bool Equivalent(object? expected, object? actual) => (expected, actual) switch
    {
        (TomlTable left, TomlTable right) => left.Count == right.Count &&
            left.All(pair => right.TryGetValue(pair.Key, out var value) && Equivalent(pair.Value, value)),
        (IEnumerable<object> left, IEnumerable<object> right) =>
            left.SequenceEqual(right, EqualityComparer<object>.Create(Equivalent)),
        _ => Equals(expected, actual)
    };
}
