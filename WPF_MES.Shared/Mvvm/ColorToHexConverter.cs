using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace WPF_MES.Shared.Converters;

public sealed class ColorToHexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not Color color) return string.Empty;
        return color.A == 255
            ? $"#{color.R:X2}{color.G:X2}{color.B:X2}"
            : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string text) return Binding.DoNothing;

        var hex = text.TrimStart('#');
        try
        {
            if (hex.Length == 6)
                return Color.FromRgb(
                    System.Convert.ToByte(hex[..2], 16),
                    System.Convert.ToByte(hex[2..4], 16),
                    System.Convert.ToByte(hex[4..6], 16));

            if (hex.Length == 8)
                return Color.FromArgb(
                    System.Convert.ToByte(hex[..2], 16),
                    System.Convert.ToByte(hex[2..4], 16),
                    System.Convert.ToByte(hex[4..6], 16),
                    System.Convert.ToByte(hex[6..8], 16));
        }
        catch
        {
            return Binding.DoNothing;
        }

        return Binding.DoNothing;
    }
}
