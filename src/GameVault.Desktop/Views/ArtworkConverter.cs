using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace GameVault.Desktop.Views;

public sealed class ArtworkConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string path ? Load(path, parameter is "Banner" ? 1200 : 240) : null;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    public static BitmapImage? Load(string path, int width)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || path[1] != ':' ||
            Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg"))
            return null;
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length is 0 or > 20 * 1024 * 1024) return null;
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (decoder is not (PngBitmapDecoder or JpegBitmapDecoder)) return null;
            var frame = decoder.Frames[0];
            if (frame.PixelWidth > 12000 || frame.PixelHeight > 12000) return null;
            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = Math.Min(frame.PixelWidth, width);
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or FormatException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }
}
