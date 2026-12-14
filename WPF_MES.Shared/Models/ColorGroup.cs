using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Media;
using WPF_MES.Shared.Converters;

namespace WPF_MES.Shared.Models;

/// <summary>
/// 颜色分组展示模型，供统计/颜色配置界面共用。
/// </summary>
public partial class ColorGroup : ObservableObject
{
    private static readonly ColorToHexConverter HexConverter = new();

    [ObservableProperty] private Color _color;
    [ObservableProperty] private string _hexCode = string.Empty;
    [ObservableProperty] private int _count;
    [ObservableProperty] private SolidColorBrush _brush;

    public ColorGroup(Color color, int count)
    {
        _brush = new SolidColorBrush(color);
        Color = color;
        Count = count;
        HexCode = HexConverter.Convert(color, typeof(string), null,
            System.Globalization.CultureInfo.InvariantCulture)?.ToString() ?? string.Empty;
    }

    partial void OnColorChanged(Color value)
    {
        HexCode = HexConverter.Convert(value, typeof(string), null,
            System.Globalization.CultureInfo.InvariantCulture)?.ToString() ?? string.Empty;
        Brush.Color = value;
    }
}
