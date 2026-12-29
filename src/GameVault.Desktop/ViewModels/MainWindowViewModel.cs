using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameVault.Application.Abstractions.Persistence;
using GameVault.Infrastructure.Logging;

namespace GameVault.Desktop.ViewModels;

public sealed record Section(string Id, string Icon, string Title, string Description);

public partial class MainWindowViewModel(IThemeStore store, OperationLog log, LibraryViewModel library) : ObservableObject
{
    public LibraryViewModel Library { get; } = library;

    public IReadOnlyList<Section> Sections { get; } =
    [
        new("Home", "\uE80F", "Trang chủ", "Game, bản lưu và hồ sơ mod trên máy này."),
        new("Library", "\uE8F1", "Thư viện", "Game trên máy này"),
        new("Mods", "\uE74C", "Quản lý mod", "Chưa có mod. Tính năng nhập và sắp xếp mod sẽ có ở P4."),
        new("Profiles", "\uE77B", "Hồ sơ", "Chưa có hồ sơ. Tính năng tạo và chuyển hồ sơ sẽ có ở P4."),
        new("Saves", "\uE74E", "Kho bản lưu", "Chưa có bản sao. Tính năng sao lưu và khôi phục sẽ có ở P5."),
        new("Builds", "\uE90F", "Build nhân vật", "Chưa có build. Tính năng lưu trang bị và relic sẽ có ở P9."),
        new("Stats", "\uE9D2", "Thống kê", "Chưa có phiên chơi. Thống kê thời gian chơi sẽ có ở P10."),
        new("Downloads", "\uE896", "Tải xuống", "Chưa có lượt tải. Phiên bản này chưa hỗ trợ tải mod."),
        new("Activity", "\uE81C", "Hoạt động", "Chưa có hoạt động. Lịch sử khởi chạy sẽ có ở P6."),
        new("Settings", "\uE713", "Cài đặt", "Giao diện được lưu trên máy này.")
    ];

    public IEnumerable<Section> Shortcuts => Sections.Where(s => s.Id is "Library" or "Saves" or "Settings");

    [ObservableProperty]
    private Section? current;

    partial void OnCurrentChanging(Section? value)
    {
        if (value?.Id != "Library" && Library.ConfirmingRemoval && !Library.RemoveCommand.IsRunning)
            Library.CancelRemoveCommand.Execute(null);
    }

    [RelayCommand]
    private void Navigate(string id) => Current = Sections.Single(section => section.Id == id);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeAction))]
    private bool isLight;

    [ObservableProperty]
    private string? errorMessage;

    public string ThemeAction => IsLight ? "Chuyển sang giao diện tối" : "Chuyển sang giao diện sáng";

    public async Task LoadAsync(CancellationToken token)
    {
        Navigate("Home");
        IsLight = await store.IsLightAsync(token);
        await Library.LoadAsync(token);
    }

    [RelayCommand]
    private async Task ToggleThemeAsync(CancellationToken token)
    {
        ErrorMessage = null;
        try
        {
            var next = !IsLight;
            await store.SetLightAsync(next, token);
            IsLight = next;
            log.Write(Operation.Settings);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.Write(Operation.Settings, error);
            ErrorMessage = "Không lưu được giao diện. Kiểm tra quyền ghi rồi thử lại.";
        }
    }
}
