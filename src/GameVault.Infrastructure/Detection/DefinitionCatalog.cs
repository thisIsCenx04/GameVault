using System.Text.Json;
using GameVault.Application.Features.Games;

namespace GameVault.Infrastructure.Detection;

public sealed class DefinitionCatalog(string directory) : IDefinitionCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true
    };

    public async Task<IReadOnlyList<GameDefinition>> ReadAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var definitions = new List<GameDefinition>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var executables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var steamAppIds = new HashSet<uint>();

        foreach (var path in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
        {
            token.ThrowIfCancellationRequested();
            var definition = await ReadDefinitionAsync(path, token).ConfigureAwait(false);

            if (!ids.Add(definition.Id))
                throw new InvalidDataException("Duplicate game definition ID.");

            if (definition.SteamAppId != 0 && !steamAppIds.Add(definition.SteamAppId))
                throw new InvalidDataException("Duplicate Steam app ID.");

            foreach (var executable in definition.Executables)
            {
                if (!executables.Add(executable))
                    throw new InvalidDataException("Duplicate executable in game definitions.");
            }

            definitions.Add(definition);
        }

        return definitions;
    }

    private static async Task<GameDefinition> ReadDefinitionAsync(string path, CancellationToken token)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        GameDefinition? definition;
        try
        {
            definition = await JsonSerializer.DeserializeAsync<GameDefinition>(stream, JsonOptions, token).ConfigureAwait(false);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Invalid game definition JSON.", error);
        }

        if (definition is null || definition.SchemaVersion != 1 ||
            string.IsNullOrWhiteSpace(definition.Id) || string.IsNullOrWhiteSpace(definition.DisplayName) ||
            string.IsNullOrWhiteSpace(definition.Loader) || string.IsNullOrWhiteSpace(definition.GameId) ||
            definition.Executables is not { Length: > 0 } || !definition.Executables.All(IsExecutableName))
        {
            throw new InvalidDataException("Invalid game definition fields or schema version.");
        }

        return definition;
    }

    private static bool IsExecutableName(string? name) =>
        name is { Length: > 4 } && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
        name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) < 0 && !name.Any(char.IsControl);
}
