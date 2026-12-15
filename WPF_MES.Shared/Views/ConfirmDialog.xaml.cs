using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace WPF_MES.Shared.Views;

/// <summary>
/// 使用共享主题资源实现的确认框，替代系统默认 MessageBox。
/// </summary>
public sealed partial class ConfirmDialog : Window
{
    private readonly MessageBoxButton _buttons;
    private readonly MessageBoxResult _cancelResult;

    public string DialogTitle { get; }
    public string MessageText { get; }

    public string IconGlyph { get; }
    public Brush IconBrush { get; }

    public Visibility OkVisibility { get; }
    public Visibility YesVisibility { get; }
    public Visibility NoVisibility { get; }
    public Visibility CancelVisibility { get; }

    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    public ConfirmDialog(
        string message,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage icon)
    {
        DialogTitle = string.IsNullOrWhiteSpace(title) ? "提示" : title;
        MessageText = message ?? string.Empty;
        _buttons = buttons;

        (IconGlyph, IconBrush) = GetIcon(icon);

        OkVisibility = buttons == MessageBoxButton.OK || buttons == MessageBoxButton.OKCancel
            ? Visibility.Visible : Visibility.Collapsed;
        YesVisibility = buttons == MessageBoxButton.YesNo || buttons == MessageBoxButton.YesNoCancel
            ? Visibility.Visible : Visibility.Collapsed;
        NoVisibility = YesVisibility;
        CancelVisibility = buttons == MessageBoxButton.OKCancel || buttons == MessageBoxButton.YesNoCancel
            ? Visibility.Visible : Visibility.Collapsed;

        _cancelResult = buttons switch
        {
            MessageBoxButton.YesNo => MessageBoxResult.No,
            MessageBoxButton.YesNoCancel => MessageBoxResult.Cancel,
            _ => MessageBoxResult.Cancel,
        };

        InitializeComponent();
        DataContext = this;

        if (buttons == MessageBoxButton.OK || buttons == MessageBoxButton.OKCancel)
            BtnOk.IsDefault = true;
        else
            BtnYes.IsDefault = true;

        BtnNo.IsCancel = buttons == MessageBoxButton.YesNo;
        BtnCancel.IsCancel = buttons == MessageBoxButton.OKCancel
                             || buttons == MessageBoxButton.YesNoCancel;

        Loaded += (_, _) => (BtnOk.IsDefault ? BtnOk : BtnYes).Focus();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (Result == MessageBoxResult.None)
            Result = _cancelResult;
        base.OnClosing(e);
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e) => CloseWith(MessageBoxResult.OK);

    private void BtnYes_Click(object sender, RoutedEventArgs e) => CloseWith(MessageBoxResult.Yes);

    private void BtnNo_Click(object sender, RoutedEventArgs e) => CloseWith(MessageBoxResult.No);

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => CloseWith(MessageBoxResult.Cancel);

    private void CloseWith(MessageBoxResult result)
    {
        Result = result;
        DialogResult = true;
        Close();
    }

    private static (string Glyph, Brush Brush) GetIcon(MessageBoxImage icon) => icon switch
    {
        MessageBoxImage.Error or MessageBoxImage.Hand or MessageBoxImage.Stop =>
            ("×", FindBrush("DangerBrush")),
        MessageBoxImage.Warning or MessageBoxImage.Exclamation =>
            ("!", FindBrush("FavoriteStarBrush")),
        MessageBoxImage.Information or MessageBoxImage.Asterisk =>
            ("i", FindBrush("PrimaryBrush")),
        _ => ("?", FindBrush("PrimaryBrush")),
    };

    private static Brush FindBrush(string key)
        => Application.Current?.TryFindResource(key) as Brush
           ?? new SolidColorBrush(Colors.Gray);
}
