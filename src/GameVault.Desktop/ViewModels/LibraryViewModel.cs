using CommunityToolkit.Mvvm.ComponentModel;
using GameVault.Application.Features.Games;

namespace GameVault.Desktop.ViewModels;

public partial class LibraryViewModel(IGameLibrary library) : ObservableObject
{
    [ObservableProperty]
    private IReadOnlyList<GameEntry> games = [];

    public async Task LoadAsync(CancellationToken token) => Games = await library.ListAsync(token);
}
