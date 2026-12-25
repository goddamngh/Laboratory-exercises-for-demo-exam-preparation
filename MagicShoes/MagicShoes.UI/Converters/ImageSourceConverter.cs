using System.Globalization;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace MagicShoes.UI.Converters;

public class ImageSourceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var fileName = value as string;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Load("pack://application:,,,/Resources/picture.png");
        }

        try
        {
            return Load($"pack://application:,,,/Resources/Images/{fileName}");
        }
        catch
        {
            return Load("pack://application:,,,/Resources/picture.png");
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;

    private static BitmapImage Load(string uri)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.UriSource = new Uri(uri, UriKind.Absolute);
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }
}