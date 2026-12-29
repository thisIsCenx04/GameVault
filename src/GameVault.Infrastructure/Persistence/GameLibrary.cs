using GameVault.Application.Features.Games;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GameVault.Infrastructure.Persistence;

internal sealed class GameRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Title { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsFavorite { get; set; }
    public List<GenreRow> Genres { get; set; } = [];
    public List<CollectionRow> Collections { get; set; } = [];
    public string CoverPath { get; set; } = string.Empty;
    public string BannerPath { get; set; } = string.Empty;
    public string LogoPath { get; set; } = string.Empty;
}

internal sealed class InstallationRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required GameRow Game { get; init; }
    public required string Directory { get; set; }
    public PlatformRow? Platform { get; set; }
    public uint? SteamAppId { get; set; }
}

internal sealed class PlatformRow
{
    public required string Key { get; init; }
    public required string Name { get; init; }
}

internal sealed class GenreRow
{
    public required string Key { get; init; }
    public required string Name { get; init; }
}

internal sealed class CollectionRow
{
    public required string Key { get; init; }
    public required string Name { get; init; }
}

internal sealed class ExecutableRow
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required InstallationRow Installation { get; init; }
    public required string Path { get; set; }
    public required string PathKey { get; set; }
}

internal sealed class GameLibrary(IDbContextFactory<GameVaultDbContext> factory) : IGameLibrary
{
    public Task<GameEntry?> AddAsync(string title, string executablePath, CancellationToken token,
        string? platform = null, string? genres = null, string? status = null, string? collections = null,
        string? coverPath = null, string? bannerPath = null, string? logoPath = null) =>
        SaveAsync(null, title, executablePath, token, platform, genres, status, collections, coverPath, bannerPath, logoPath);

    public Task<GameEntry?> UpdateAsync(GameEntry original, string title, string executablePath, CancellationToken token,
        string? platform = null, string? genres = null, string? status = null, string? collections = null,
        string? coverPath = null, string? bannerPath = null, string? logoPath = null) =>
        SaveAsync(original, title, executablePath, token, platform, genres, status, collections, coverPath, bannerPath, logoPath);

    private Task<GameEntry?> SaveAsync(GameEntry? original, string title, string executablePath, CancellationToken token,
        string? platform, string? genres, string? status, string? collections,
        string? coverPath, string? bannerPath, string? logoPath) =>
        Task.Run<GameEntry?>(async () =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(title);
            ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
            if (!Path.IsPathFullyQualified(executablePath) ||
                !Path.GetExtension(executablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Expected an absolute .exe path.", nameof(executablePath));

            var path = Path.GetFullPath(executablePath);
            if (path != original?.ExecutablePath && !File.Exists(path))
                throw new FileNotFoundException("Executable unavailable.");
            var cover = ResolveArtworkPath(coverPath, original?.CoverPath, nameof(coverPath));
            var banner = ResolveArtworkPath(bannerPath, original?.BannerPath, nameof(bannerPath));
            var logo = ResolveArtworkPath(logoPath, original?.LogoPath, nameof(logoPath));

            var key = path.ToUpperInvariant();
            var directory = Path.GetDirectoryName(path)!;
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            ExecutableRow row;
            if (original is null)
            {
                row = new ExecutableRow
                {
                    Installation = new InstallationRow
                    {
                        Game = new GameRow { Title = title.Trim() },
                        Directory = directory
                    },
                    Path = path, PathKey = key
                };
                db.Add(row);
            }
            else
            {
                row = await FindCurrentAsync(db, original, token);
                row.Installation.Game.Title = title.Trim();
                row.Installation.Directory = directory;
                if (row.PathKey != key) row.Installation.SteamAppId = null;
                row.Path = path;
                row.PathKey = key;
            }

            if (platform is not null)
            {
                row.Installation.Platform = await ResolvePlatformAsync(db, platform.Trim(), token);
            }

            if (genres is not null)
            {
                row.Installation.Game.Genres = await ResolveGenresAsync(db, genres, token);
            }

            if (status is not null)
            {
                row.Installation.Game.Status = status.Trim();
            }

            if (collections is not null)
            {
                row.Installation.Game.Collections = await ResolveCollectionsAsync(db, collections, token);
            }

            var game = row.Installation.Game;
            game.CoverPath = cover;
            game.BannerPath = banner;
            game.LogoPath = logo;

            try
            {
                await db.SaveChangesAsync(token);
            }
            catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
            {
                // SQLITE_CONSTRAINT_UNIQUE: another request may have registered the same path.
                if (await db.Set<ExecutableRow>().AnyAsync(e => e.PathKey == key, token))
                    return null;
                throw;
            }
            await transaction.CommitAsync(token);
            return ToEntry(row);
        }, token);

    private static string ResolveArtworkPath(string? input, string? current, string parameterName)
    {
        if (input is null)
        {
            return current ?? string.Empty;
        }

        var path = input.Trim();
        if (path.Length == 0)
        {
            return string.Empty;
        }

        if (path.Length < 3 || !char.IsAsciiLetter(path[0]) || path[1] != ':' || path[2] is not ('\\' or '/') ||
            !Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("Expected an absolute path on a local drive.", parameterName);
        }

        path = Path.GetFullPath(path);
        if (Path.GetExtension(path).ToUpperInvariant() is not (".JPG" or ".JPEG" or ".PNG"))
        {
            throw new ArgumentException("Expected a JPG, JPEG, or PNG image.", parameterName);
        }

        if (path != current)
        {
            if (new DriveInfo(Path.GetPathRoot(path)!).DriveType == DriveType.Network)
            {
                throw new ArgumentException("Expected an absolute path on a local drive.", parameterName);
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Image unavailable.");
            }
        }

        return path;
    }

    private static async Task<PlatformRow?> ResolvePlatformAsync(GameVaultDbContext db, string name, CancellationToken token)
    {
        if (name.Length == 0)
        {
            return null;
        }

        var key = name.ToUpperInvariant();
        return await db.Set<PlatformRow>().FindAsync([key], token) ?? new PlatformRow { Key = key, Name = name };
    }

    private static async Task<List<GenreRow>> ResolveGenresAsync(GameVaultDbContext db, string genres, CancellationToken token)
    {
        var requested = ParseNames(genres).Select(name => new GenreRow { Key = name.ToUpperInvariant(), Name = name }).ToArray();
        if (requested.Length == 0)
        {
            return [];
        }

        var keys = requested.Select(genre => genre.Key).ToArray();
        var existing = await db.Set<GenreRow>().Where(genre => keys.Contains(genre.Key))
            .ToDictionaryAsync(genre => genre.Key, token);
        return requested.Select(genre => existing.GetValueOrDefault(genre.Key) ?? genre).ToList();
    }

    private static async Task<List<CollectionRow>> ResolveCollectionsAsync(GameVaultDbContext db, string collections,
        CancellationToken token)
    {
        var requested = ParseNames(collections)
            .Select(name => new CollectionRow { Key = name.ToUpperInvariant(), Name = name }).ToArray();
        if (requested.Length == 0)
        {
            return [];
        }

        var keys = requested.Select(collection => collection.Key).ToArray();
        var existing = await db.Set<CollectionRow>().Where(collection => keys.Contains(collection.Key))
            .ToDictionaryAsync(collection => collection.Key, token);
        return requested.Select(collection => existing.GetValueOrDefault(collection.Key) ?? collection).ToList();
    }

    private static IEnumerable<string> ParseNames(string names) =>
        names.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    private static async Task<ExecutableRow> FindCurrentAsync(GameVaultDbContext db, GameEntry original, CancellationToken token)
    {
        var row = await WithMetadata(db).SingleOrDefaultAsync(e => e.Installation.Game.Id == original.GameId &&
            e.Path == original.ExecutablePath && e.Installation.Game.Title == original.Title, token);

        if (row is null || ToEntry(row) != original)
        {
            throw new InvalidOperationException("Library entry has changed.");
        }

        return row;
    }

    private static IQueryable<ExecutableRow> WithMetadata(GameVaultDbContext db) =>
        db.Set<ExecutableRow>()
            .Include(e => e.Installation).ThenInclude(i => i.Platform)
            .Include(e => e.Installation).ThenInclude(i => i.Game).ThenInclude(g => g.Genres)
            .Include(e => e.Installation).ThenInclude(i => i.Game).ThenInclude(g => g.Collections)
            .AsSingleQuery();

    private static GameEntry ToEntry(ExecutableRow row)
    {
        var game = row.Installation.Game;
        var genres = string.Join(", ", game.Genres.Select(genre => genre.Name).Order(StringComparer.OrdinalIgnoreCase));
        var collections = string.Join(", ", game.Collections.Select(collection => collection.Name)
            .Order(StringComparer.OrdinalIgnoreCase));
        return new GameEntry(game.Id, game.Title, row.Path, row.Installation.Platform?.Name ?? string.Empty,
            genres, game.Status, game.IsFavorite, collections, game.CoverPath, game.BannerPath, game.LogoPath,
            row.Installation.SteamAppId);
    }

    public Task<ImportResult> ImportAsync(IReadOnlyList<DetectedGame> games, CancellationToken token) =>
        Task.Run(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var rows = await db.Set<ExecutableRow>().Include(e => e.Installation).ThenInclude(i => i.Platform)
                .ToListAsync(token);
            var byPath = rows.ToDictionary(e => e.PathKey);
            var bySteam = rows.Where(e => e.Installation.SteamAppId.HasValue)
                .ToDictionary(e => e.Installation.SteamAppId!.Value);
            PlatformRow? steam = null;
            int added = 0, updated = 0, skipped = 0;
            foreach (var item in games)
            {
                token.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(item.Title) || !Path.IsPathFullyQualified(item.ExecutablePath) ||
                    !Path.GetExtension(item.ExecutablePath).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
                    !File.Exists(item.ExecutablePath))
                {
                    skipped++;
                    continue;
                }
                var path = Path.GetFullPath(item.ExecutablePath);
                var key = path.ToUpperInvariant();
                var directory = Path.GetDirectoryName(path)!;
                var appId = item.SteamAppId;
                if (appId != 0) steam ??= await ResolvePlatformAsync(db, "Steam", token);
                if (byPath.TryGetValue(key, out var existing))
                {
                    if (appId != 0 && existing.Installation.SteamAppId is null && !bySteam.ContainsKey(appId))
                    {
                        existing.Installation.SteamAppId = appId;
                        existing.Installation.Platform ??= steam;
                        bySteam.Add(appId, existing);
                        updated++;
                    }
                    continue;
                }
                if (bySteam.TryGetValue(appId, out var moved))
                {
                    if (File.Exists(moved.Path))
                    {
                        skipped++;
                        continue;
                    }
                    byPath.Remove(moved.PathKey);
                    moved.Path = path;
                    moved.PathKey = key;
                    moved.Installation.Directory = directory;
                    byPath.Add(key, moved);
                    updated++;
                    continue;
                }
                var row = new ExecutableRow
                {
                    Path = path, PathKey = key,
                    Installation = new InstallationRow
                    {
                        Game = new GameRow { Title = item.Title.Trim() }, Directory = directory,
                        Platform = appId == 0 ? null : steam, SteamAppId = appId == 0 ? null : appId
                    }
                };
                db.Add(row);
                byPath.Add(key, row);
                if (appId != 0) bySteam.Add(appId, row);
                added++;
            }
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return new ImportResult(added, updated, skipped);
        }, token);

    public Task SetFavoriteAsync(GameEntry original, bool isFavorite, CancellationToken token) =>
        Task.Run(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var row = await FindCurrentAsync(db, original, token);
            row.Installation.Game.IsFavorite = isFavorite;
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }, token);

    public Task RemoveAsync(GameEntry original, CancellationToken token) =>
        Task.Run(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var row = await FindCurrentAsync(db, original, token);
            var installation = row.Installation;
            var game = installation.Game;
            db.Remove(row);
            if (!await db.Set<ExecutableRow>().AnyAsync(e => e.Installation.Id == installation.Id && e.Id != row.Id, token))
            {
                db.Remove(installation);
                if (!await db.Set<InstallationRow>().AnyAsync(i => i.Game.Id == game.Id && i.Id != installation.Id, token))
                    db.Remove(game);
            }
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }, token);

    public Task<IReadOnlyList<GameEntry>> ListAsync(CancellationToken token) =>
        Task.Run<IReadOnlyList<GameEntry>>(async () =>
        {
            await using var db = await factory.CreateDbContextAsync(token);
            var rows = await WithMetadata(db).AsNoTracking()
                .OrderBy(e => e.Installation.Game.Title).ThenBy(e => e.PathKey)
                .ToListAsync(token);
            return rows.Select(ToEntry).ToArray();
        }, token);
}
