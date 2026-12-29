using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameVault.Application.Features.Games;
using GameVault.Infrastructure.Logging;
using System.IO;

namespace GameVault.Desktop.ViewModels;

public partial class LibraryViewModel(IGameLibrary library, OperationLog log) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<GameEntry> games = [];

    [ObservableProperty] private bool editing;
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string executablePath = "";
    [ObservableProperty] private string? error;

    public async Task LoadAsync(CancellationToken token) => Games = await library.ListAsync(token);

    [RelayCommand]
    private void BeginAdd() => Editing = true;

    [RelayCommand]
    private void CancelAdd()
    {
        Editing = false;
        Title = ExecutablePath = "";
        Error = null;
    }

    [RelayCommand]
    private async Task AddAsync(CancellationToken token)
    {
        Error = null;
        if (string.IsNullOrWhiteSpace(Title))
        {
            Error = "Nhập tên game để hiển thị trong thư viện.";
            return;
        }
        try
        {
            var entry = await library.AddAsync(Title, ExecutablePath.Trim().Trim('"'), token);
            if (entry is null)
            {
                Error = "Tệp này đã có trong thư viện. Hãy chọn tệp khác.";
                return;
            }
            Games = Games.Append(entry).OrderBy(g => g.Title, StringComparer.Ordinal)
                .ThenBy(g => g.ExecutablePath, StringComparer.OrdinalIgnoreCase).ToArray();
            log.Write(Operation.AddGame);
            CancelAdd();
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
            log.Write(Operation.AddGame, error);
            Error = "Không lưu được game. Kiểm tra quyền ghi rồi thử lại.";
        }
    }
}
