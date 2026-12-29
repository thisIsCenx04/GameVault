using System.IO;
using System.Windows;
using GameVault.Desktop.ViewModels;
using Microsoft.Win32;

namespace GameVault.Desktop.Views;

public partial class LibraryView : System.Windows.Controls.UserControl
{
    public LibraryView()
    {
        InitializeComponent();
        GamePath.IsVisibleChanged += (_, _) =>
        {
            if (GamePath.IsVisible) GamePath.Focus();
        };
    }

    private void Browse(object sender, RoutedEventArgs args)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp chạy game",
            Filter = "Ứng dụng Windows (*.exe)|*.exe",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        var model = (LibraryViewModel)DataContext;
        if (string.IsNullOrWhiteSpace(model.Title) ||
            model.Title == Path.GetFileNameWithoutExtension(model.ExecutablePath))
            model.Title = Path.GetFileNameWithoutExtension(dialog.FileName);
        model.ExecutablePath = dialog.FileName;
        model.Error = null;
        GameName.Focus();
        GameName.SelectAll();
    }

    private void BrowseSteamRoot(object sender, RoutedEventArgs args)
    {
        var dialog = new OpenFolderDialog { Title = "Chọn thư mục Steam" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        SteamRoot.Text = dialog.FolderName;
        SteamRoot.Focus();
    }

    private void BrowseArtwork(object sender, RoutedEventArgs args)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh game",
            Filter = "Ảnh PNG và JPEG (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        if (sender is System.Windows.Controls.Button { Tag: string name } &&
            FindName(name) is System.Windows.Controls.TextBox target)
        {
            target.Text = dialog.FileName;
            target.Focus();
        }
    }
}
