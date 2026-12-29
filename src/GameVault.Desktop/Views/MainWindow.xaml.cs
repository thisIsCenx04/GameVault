using GameVault.Desktop.ViewModels;

namespace GameVault.Desktop.Views;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow(MainWindowViewModel model)
    {
        InitializeComponent();
        DataContext = model;
    }
}
