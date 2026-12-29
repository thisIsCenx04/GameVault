using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Logging;
using System.IO;

namespace GameVault.Desktop.ViewModels;

public partial class LibraryViewModel(IGameLibrary library, OperationLog log) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGames))]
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
        if (value.Count == 0) ClearSearch();
        FilteredGames = GameSearch.Filter(value, SearchText);
    }

    partial void OnSearchTextChanged(string value) => FilteredGames = GameSearch.Filter(Games, value);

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
        Editing = true;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        Editing = false;
        Original = null;
        Title = ExecutablePath = "";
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
            var entry = Original is null
                ? await library.AddAsync(Title, path, token)
                : await library.UpdateAsync(Original, Title, path, token);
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
