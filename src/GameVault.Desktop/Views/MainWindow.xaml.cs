using GameVault.Desktop.ViewModels;
using System.Windows;

namespace GameVault.Desktop.Views;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow(MainWindowViewModel model)
    {
        InitializeComponent();
        ApplyTheme(model.IsLight);
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(model.IsLight)) ApplyTheme(model.IsLight);
        };
        DataContext = model;
    }

    private void ApplyTheme(bool light)
    {
        var name = light ? "Light" : "Dark";
        Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/GameVault.Desktop;component/Resources/{name}.xaml", UriKind.Relative)
        };
    }
}
