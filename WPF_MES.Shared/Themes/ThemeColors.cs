using System.ComponentModel;
using System.Windows.Media;

namespace WPF_MES.Shared.Themes;

/// <summary>
/// 统一明暗主题调色板。XAML 资源统一从此处取色。
/// </summary>
public sealed class ThemePalette : INotifyPropertyChanged
{
    private static readonly string[] ThemePropertyNames =
    {
        nameof(PrimaryColor), nameof(PrimaryHoverColor), nameof(PrimaryGradientMidColor),
        nameof(DangerColor), nameof(DangerHoverColor),
        nameof(InfoHeaderColor), nameof(TableHeaderColor), nameof(SuccessHeaderColor), nameof(SuccessTextColor),
        nameof(PageBackgroundColor), nameof(CardBackgroundColor), nameof(CardBorderColor),
        nameof(GridLineColor), nameof(SecondaryBgColor), nameof(SecondaryHoverColor),
        nameof(PreviewSurfaceColor),
        nameof(SecondaryBorderColor), nameof(DisabledBgColor), nameof(DisabledFgColor),
        nameof(TextPrimaryColor), nameof(TextSecondaryColor), nameof(LabelTextColor),
        nameof(RowOddColor), nameof(RowEvenColor), nameof(RowHoverColor), nameof(RowSelectedColor),
        nameof(ValueRedColor), nameof(RowNgColor),
        nameof(DarkPanelColor), nameof(DarkPanelDeepColor),
        nameof(FavoriteStarColor), nameof(OnPrimaryColor), nameof(ShadowColor),
        nameof(SidebarGroupColor), nameof(SidebarGroupHoverColor),
        nameof(SidebarItemColor), nameof(SidebarItemHoverColor),
        nameof(SidebarTextColor), nameof(SidebarTextSubColor), nameof(SidebarTextHintColor),
        nameof(ScrollTrackColor), nameof(ScrollThumbColor),
        nameof(ScrollThumbHoverColor), nameof(ScrollThumbDragColor)
    };

    public static ThemePalette Current { get; } = new();

    private bool _useDark;

    public bool UseDark
    {
        get => _useDark;
        set
        {
            if (_useDark == value) return;
            _useDark = value;
            foreach (var name in ThemePropertyNames)
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(UseDark)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // ===== 明色 =====
    public Color PrimaryColor => UseDark ? C("#6E9BC4") : C("#007ACC");
    public Color PrimaryGradientMidColor => UseDark ? C("#4f8bc2") : C("#2F96D6");
    public Color PrimaryHoverColor => UseDark ? C("#83AECF") : C("#4FA8E0");
    public Color DangerColor => UseDark ? C("#C57979") : C("#E53935");
    public Color DangerHoverColor => UseDark ? C("#D08A8A") : C("#C62828");
    public Color InfoHeaderColor => UseDark ? C("#1E293B") : C("#EFF6FF");
    public Color TableHeaderColor => UseDark ? C("#25364A") : C("#DBEAFE");
    public Color SuccessHeaderColor => UseDark ? C("#064E3B") : C("#ECFDF5");
    public Color SuccessTextColor => UseDark ? C("#6EE7B7") : C("#047857");
    public Color PageBackgroundColor => UseDark ? C("#0B1120") : C("#F8FAFC");
    public Color CardBackgroundColor => UseDark ? C("#111827") : C("#FFFFFF");
    public Color CardBorderColor => UseDark ? C("#334155") : C("#DBEAFE");
    public Color GridLineColor => UseDark ? C("#1E293B") : C("#E5EFFB");
    public Color SecondaryBgColor => UseDark ? C("#1E293B") : C("#F0F8FF");
    public Color PreviewSurfaceColor => UseDark ? C("#1E293B") : C("#D7E6F5");
    public Color SecondaryHoverColor => UseDark ? C("#334155") : C("#DBEAFE");
    public Color SecondaryBorderColor => UseDark ? C("#475569") : C("#CBD5E1");
    public Color DisabledBgColor => UseDark ? C("#1E293B") : C("#F1F5F9");
    public Color DisabledFgColor => UseDark ? C("#64748B") : C("#94A3B8");
    public Color TextPrimaryColor => UseDark ? C("#F8FAFC") : C("#0F172A");
    public Color TextSecondaryColor => UseDark ? C("#eaeff5") : C("#475569");
    public Color LabelTextColor => UseDark ? C("#E5E7EB") : C("#0B1F33");
    public Color RowOddColor => UseDark ? C("#0B1120") : C("#FFFFFF");
    public Color RowEvenColor => UseDark ? C("#1E293B") : C("#D3E4F7");
    public Color RowHoverColor => UseDark ? C("#22344A") : C("#B9D2EF");
    public Color RowSelectedColor => UseDark ? C("#164E63") : C("#A9CAF0");
    public Color ValueRedColor => DangerColor;
    public Color RowNgColor => UseDark ? C("#c02929") : C("#C62828");
    public Color DarkPanelColor => UseDark ? C("#020617") : C("#1E293B");
    public Color DarkPanelDeepColor => C("#0F172A");
    public Color FavoriteStarColor => UseDark ? C("#FBBF24") : C("#F59E0B");
    public Color OnPrimaryColor => UseDark ? C("#0B1120") : C("#FFFFFF");
    public Color ShadowColor => UseDark ? C("#000000") : C("#0F172A");

    // ===== 侧栏：随主题切换 =====
    public Color SidebarGroupColor => UseDark ? C("#1E293B") : C("#C3D8F0");
    public Color SidebarGroupHoverColor => UseDark ? C("#334155") : C("#A8C7E8");
    public Color SidebarItemColor => UseDark ? C("#0F172A") : C("#F8FBFF");
    public Color SidebarItemHoverColor => UseDark ? C("#1E293B") : C("#DBEAFE");
    public Color SidebarTextColor => UseDark ? C("#F8FAFC") : C("#0C4A6E");
    public Color SidebarTextSubColor => UseDark ? C("#CBD5E1") : C("#0369A1");
    public Color SidebarTextHintColor => UseDark ? C("#94A3B8") : C("#0284C7");

    // ===== 滚动条：统一动态主题 =====
    public Color ScrollTrackColor => UseDark ? C("#0F172A") : C("#F0F8FF");
    public Color ScrollThumbColor => UseDark ? C("#64748B") : C("#93C5FD");
    public Color ScrollThumbHoverColor => C("#94A3B8");
    public Color ScrollThumbDragColor => PrimaryColor;

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex)!;
}

/// <summary>
/// 主题切换入口：设置 UseDark 后所有绑定到 ThemePalette 的画刷自动更新。
/// </summary>
public static class ThemeColors
{
    public static bool UseDark
    {
        get => ThemePalette.Current.UseDark;
        set => ThemePalette.Current.UseDark = value;
    }
}
