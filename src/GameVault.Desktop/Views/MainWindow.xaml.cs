using GameVault.Desktop.ViewModels;
using System.Windows;

namespace GameVault.Desktop.Views;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow(MainWindowViewModel model)
    {
        InitializeComponent();
        SizeChanged += (_, _) => Hero.Height = Math.Clamp(Math.Min(ActualWidth * .23, ActualHeight * .35), 168, 246);
        ApplyTheme(model.IsLight);
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(model.IsLight)) ApplyTheme(model.IsLight);
            if (args.PropertyName == nameof(model.Current))
            {
                ContentScroll.ScrollToTop();
                Navigation.ScrollIntoView(model.Current);
            }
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
