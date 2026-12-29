using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameVault.Application.Abstractions.Persistence;
using GameVault.Infrastructure.Logging;

namespace GameVault.Desktop.ViewModels;

public partial class MainWindowViewModel(IThemeStore store, OperationLog log) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeAction))]
    private bool isLight;

    [ObservableProperty]
    private string? errorMessage;

    public string ThemeAction => IsLight ? "Chuyển sang giao diện tối" : "Chuyển sang giao diện sáng";

    public async Task LoadAsync(CancellationToken token) => IsLight = await store.IsLightAsync(token);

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
