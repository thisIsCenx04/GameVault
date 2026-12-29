using System.Xml.Linq;
using Xunit;

namespace GameVault.IntegrationTests.Desktop;

public sealed class ThemeContrastTests
{
    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void TextOnSolidSurfacesMeetsMinimumContrast(string theme)
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var dictionary = XElement.Load(Path.Combine(AppContext.BaseDirectory, "Themes", theme + ".xaml"));
        var colors = dictionary.Elements()
            .Where(element => element.Name.LocalName == "SolidColorBrush")
            .ToDictionary(element => element.Attribute(x + "Key")!.Value,
                element => element.Attribute("Color")!.Value);

        foreach (var surface in new[] { "CanvasBrush", "Surface", "Rail" })
        foreach (var text in new[] { "Ink", "Subtle", "Accent", "Error" })
            Check(text, surface);
        Check("Accent", "Selection");
        Check("Subtle", "Line");

        void Check(string foreground, string background)
        {
            var a = Luminance(colors[foreground]);
            var b = Luminance(colors[background]);
            var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
            Assert.True(ratio >= 4.5, $"{theme} {foreground} on {background}: {ratio:F3}:1, expected at least 4.5:1.");
        }
    }

    private static double Luminance(string hex)
    {
        Assert.Matches("^#[0-9A-Fa-f]{6}$", hex);
        return 0.2126 * Linear(1) + 0.7152 * Linear(3) + 0.0722 * Linear(5);

        double Linear(int start)
        {
            var channel = Convert.ToByte(hex.Substring(start, 2), 16) / 255.0;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
    }
}
