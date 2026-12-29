using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Logging;
using GameVault.Desktop.Views;
using System.IO;

namespace GameVault.Desktop.ViewModels;

public sealed record FilterOption(string? Value)
{
    public override string ToString() => Value switch
    {
        null => "Tất cả",
        "" => "Chưa phân loại",
        _ => Value
    };
}

public partial class LibraryViewModel(IGameLibrary library, OperationLog log, ISteamScanner scanner) : ObservableObject
{
    [ObservableProperty] private string steamRoot = "";
    [ObservableProperty] private string? scanMessage;

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task ScanSteamAsync(CancellationToken token)
    {
        var root = SteamRoot.Trim().Trim('"');
        ScanMessage = "Đang tìm game…";
        try
        {
            var scan = await scanner.ScanAsync(root.Length == 0 ? null : root, token);
            var imported = await library.ImportAsync(scan.Games, token);
            await LoadAsync(CancellationToken.None);
            ScanMessage = $"Tìm thấy {scan.Games.Count} game. Đã thêm {imported.Added}, cập nhật {imported.Updated}, bỏ qua {scan.Skipped + imported.Skipped}.";
            log.Write(Operation.Scan);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            ScanMessage = "Đã hủy quét.";
        }
        catch (Exception error)
        {
            log.Write(Operation.Scan, error);
            ScanMessage = error switch
            {
                DirectoryNotFoundException or ArgumentException => "Không tìm thấy Steam. Chọn thư mục chứa steamapps.",
                InvalidDataException => "Không đọc được cấu hình nhận diện game. Kiểm tra thư mục definitions.",
                _ => "Không thể hoàn tất quét. Kiểm tra quyền truy cập và thử lại."
            };
        }
    }

    private static readonly FilterOption All = new(Value: null);
    private const string Unset = "Chưa phân loại";
    public IReadOnlyList<string> PlayStatuses { get; } = [Unset, "Chưa chơi", "Đang chơi", "Đã hoàn thành", "Tạm dừng"];
    [ObservableProperty] private string platform = "";
    [ObservableProperty] private string genreText = "";
    [ObservableProperty] private string collectionText = "";
    [ObservableProperty] private string coverPath = "";
    [ObservableProperty] private string bannerPath = "";
    [ObservableProperty] private string logoPath = "";
    [ObservableProperty] private string status = Unset;

    public IReadOnlyList<FilterOption> Platforms { get; private set; } = [All];
    public IReadOnlyList<FilterOption> Genres { get; private set; } = [All];
    public IReadOnlyList<FilterOption> Statuses { get; private set; } = [All];
    public IReadOnlyList<FilterOption> Collections { get; private set; } = [All];
    [ObservableProperty] private FilterOption filterPlatform = All;
    [ObservableProperty] private FilterOption filterGenre = All;
    [ObservableProperty] private FilterOption filterStatus = All;
    [ObservableProperty] private FilterOption filterCollection = All;
    [ObservableProperty] private bool favoritesOnly;
    [ObservableProperty] private string? favoriteError;
    public bool HasFilters => FavoritesOnly || FilterPlatform != All || FilterGenre != All || FilterStatus != All || FilterCollection != All;
    public bool HasCriteria => HasSearch || HasFilters;

    private static FilterOption[] Options(IEnumerable<string> values, FilterOption selected) =>
        [All, new(""), .. values.Append(selected.Value ?? "").Where(v => v.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)
            .Select(v => new FilterOption(v))];

    [RelayCommand]
    private void ClearFilters()
    {
        FavoritesOnly = false;
        FilterPlatform = FilterGenre = FilterStatus = FilterCollection = All;
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(GameEntry game, CancellationToken token)
    {
        FavoriteError = null;
        try
        {
            var next = !game.IsFavorite;
            await library.SetFavoriteAsync(game, next, token);
            Games = Games.Select(g => g.GameId == game.GameId ? g with { IsFavorite = next } : g).ToArray();
            log.Write(Operation.SetFavorite);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.Write(Operation.SetFavorite, error);
            FavoriteError = error is InvalidOperationException
                ? "Dữ liệu đã thay đổi. Mở lại GameVault để lấy thông tin mới nhất."
                : "Không lưu được lựa chọn yêu thích. Kiểm tra quyền ghi rồi thử lại.";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGames), nameof(HasNoResults))]
    private IReadOnlyList<GameEntry> games = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearch))]
    private string searchText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoResults))]
    private IReadOnlyList<GameEntry> filteredGames = [];

    public bool HasGames => Games.Count > 0;
    public bool HasSearch => !string.IsNullOrWhiteSpace(SearchText);
    public bool HasNoResults => HasGames && FilteredGames.Count == 0;

    partial void OnGamesChanged(IReadOnlyList<GameEntry> value)
    {
        FavoriteError = null;
        if (value.Count == 0)
        {
            ClearSearch();
            ClearFilters();
        }
        Platforms = Options(value.Select(g => g.Platform), FilterPlatform);
        Genres = Options(value.SelectMany(g => g.Genres.Split(',', StringSplitOptions.TrimEntries)), FilterGenre);
        Statuses = Options(PlayStatuses.Skip(1).Concat(value.Select(g => g.Status)), FilterStatus);
        Collections = Options(value.SelectMany(g => g.Collections.Split(',', StringSplitOptions.TrimEntries)), FilterCollection);
        OnPropertyChanged(nameof(Platforms));
        OnPropertyChanged(nameof(Genres));
        OnPropertyChanged(nameof(Statuses));
        OnPropertyChanged(nameof(Collections));
        RefreshResults();
    }

    partial void OnSearchTextChanged(string value) => RefreshResults();
    partial void OnFilterPlatformChanged(FilterOption value) => RefreshResults();
    partial void OnFilterGenreChanged(FilterOption value) => RefreshResults();
    partial void OnFilterStatusChanged(FilterOption value) => RefreshResults();
    partial void OnFilterCollectionChanged(FilterOption value) => RefreshResults();
    partial void OnFavoritesOnlyChanged(bool value) => RefreshResults();

    private void RefreshResults()
    {
        var results = GameSearch.Filter(Games, SearchText, FilterPlatform.Value, FilterGenre.Value, FilterStatus.Value, FavoritesOnly, FilterCollection.Value);
        // Preserve row controls and their automation peers when only the criteria changed.
        if (!FilteredGames.SequenceEqual(results))
            FilteredGames = results;
        OnPropertyChanged(nameof(HasFilters));
        OnPropertyChanged(nameof(HasCriteria));
    }

    [RelayCommand]
    private void ClearSearch() => SearchText = "";

    [ObservableProperty] private bool editing;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitle), nameof(SaveLabel))]
    private GameEntry? original;
    public string EditorTitle => Original is null ? "Thêm game từ máy tính" : "Sửa thông tin game";
    public string SaveLabel => Original is null ? "Lưu vào thư viện" : "Lưu thay đổi";
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string executablePath = "";
    [ObservableProperty] private string? error;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConfirmingRemoval))]
    private GameEntry? pendingRemoval;
    public bool ConfirmingRemoval => PendingRemoval is not null;

    [RelayCommand]
    private void BeginRemove(GameEntry game) => PendingRemoval = game;

    [RelayCommand]
    private void CancelRemove()
    {
        PendingRemoval = null;
        Error = null;
    }

    [RelayCommand]
    private async Task RemoveAsync(CancellationToken token)
    {
        if (PendingRemoval is not { } game) return;
        Error = null;
        try
        {
            await library.RemoveAsync(game, token);
            Games = Games.Where(g => g != game).ToArray();
            CancelRemove();
            log.Write(Operation.RemoveGame);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.Write(Operation.RemoveGame, error);
            Error = error is InvalidOperationException
                ? "Dữ liệu đã thay đổi. Mở lại GameVault để lấy thông tin mới nhất."
                : "Không xóa được liên kết. Kiểm tra quyền ghi rồi thử lại.";
        }
    }

    public async Task LoadAsync(CancellationToken token) => Games = await library.ListAsync(token);

    [RelayCommand]
    private void BeginAdd() => Editing = true;

    [RelayCommand]
    private void BeginEdit(GameEntry game)
    {
        Original = game;
        Title = game.Title;
        ExecutablePath = game.ExecutablePath;
        Platform = game.Platform;
        GenreText = game.Genres;
        CollectionText = game.Collections;
        CoverPath = game.CoverPath;
        BannerPath = game.BannerPath;
        LogoPath = game.LogoPath;
        Status = game.Status.Length == 0 ? Unset : game.Status;
        Editing = true;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        Editing = false;
        Original = null;
        Title = ExecutablePath = "";
        Platform = GenreText = CollectionText = "";
        CoverPath = BannerPath = LogoPath = "";
        Status = Unset;
        Error = null;
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken token)
    {
        var operation = Original is null ? Operation.AddGame : Operation.EditGame;
        Error = null;
        if (string.IsNullOrWhiteSpace(Title))
        {
            Error = "Nhập tên game để hiển thị trong thư viện.";
            return;
        }
        try
        {
            var path = ExecutablePath.Trim().Trim('"');
            var cover = CoverPath.Trim().Trim('"');
            var banner = BannerPath.Trim().Trim('"');
            var logo = LogoPath.Trim().Trim('"');
            var original = Original;
            if (!await Task.Run(() => Valid(cover, original?.CoverPath) && Valid(banner, original?.BannerPath)
                && Valid(logo, original?.LogoPath), token))
            {
                Error = "Không đọc được ảnh. Chọn ảnh PNG hoặc JPEG trên máy, tối đa 20 MB và 12.000 px mỗi chiều.";
                return;
            }
            static bool Valid(string path, string? old) =>
                path.Length == 0 || path == old || ArtworkConverter.Load(path, 128) is not null;
            var playStatus = Status == Unset ? "" : Status;
            var entry = Original is null
                ? await library.AddAsync(Title, path, token, Platform, GenreText, playStatus, CollectionText, cover, banner, logo)
                : await library.UpdateAsync(Original, Title, path, token, Platform, GenreText, playStatus, CollectionText, cover, banner, logo);
            if (entry is null)
            {
                Error = "Tệp này đã có trong thư viện. Hãy chọn tệp khác.";
                return;
            }
            Games = Games.Where(g => g != Original).Append(entry).OrderBy(g => g.Title, StringComparer.Ordinal)
                .ThenBy(g => g.ExecutablePath, StringComparer.OrdinalIgnoreCase).ToArray();
            log.Write(operation);
            CancelEdit();
        }
        catch (ArgumentException)
        {
            Error = "Chọn tệp .exe hoặc nhập đường dẫn đầy đủ tới tệp.";
        }
        catch (FileNotFoundException)
        {
            Error = "Không tìm thấy tệp .exe. Kiểm tra đường dẫn và quyền truy cập.";
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.Write(operation, error);
            Error = error is InvalidOperationException
                ? "Dữ liệu đã thay đổi. Mở lại GameVault để lấy thông tin mới nhất."
                : "Không lưu được game. Kiểm tra quyền ghi rồi thử lại.";
        }
    }
}
