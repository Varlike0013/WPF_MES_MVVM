using System.Windows;
using WPF_MES.Shared.Views;

namespace WPF_MES.Shared;

/// <summary>
/// 使用 <see cref="ConfirmDialog"/> 替代系统 MessageBox。
/// 方法签名与 MessageBox.Show 常用重载一致，便于直接替换。
/// </summary>
public static class ThemedMessageBox
{
    public static MessageBoxResult Show(string messageBoxText)
        => Show(messageBoxText, "提示", MessageBoxButton.OK, MessageBoxImage.Information);

    public static MessageBoxResult Show(string messageBoxText, string caption)
        => Show(messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.Information);

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button)
        => Show(messageBoxText, caption, button,
            button == MessageBoxButton.OK ? MessageBoxImage.Information : MessageBoxImage.Question);

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon)
    {
        Logger.Info($"[DIALOG] Show requested: {caption}, buttons={button}");

        var app = Application.Current;
        if (app is null)
        {
            Logger.Error("[DIALOG] Application.Current is null");
            return MessageBoxResult.None;
        }

        if (app.Dispatcher.CheckAccess())
            return ShowCore(messageBoxText, caption, button, icon);

        return app.Dispatcher.Invoke(
            () => ShowCore(messageBoxText, caption, button, icon));
    }

    private static MessageBoxResult ShowCore(
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon)
    {
        try
        {
            // 主程序本身通过 ShowDialog 运行，给确认框再设 Owner 会造成嵌套模态卡死。
            // 使用独立窗口 + 屏幕居中，避免任何父子模态关系。
            var dialog = new ConfirmDialog(messageBoxText, caption, button, icon)
            {
                Owner = null,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowActivated = true,
                Topmost = true,
            };

            Logger.Info("[DIALOG] Calling ShowDialog");
            dialog.ShowDialog();
            Logger.Info($"[DIALOG] Closed, result={dialog.Result}");
            return dialog.Result;
        }
        catch (Exception ex)
        {
            Logger.Error($"[DIALOG] Failed: {ex}");
            return button == MessageBoxButton.YesNo ? MessageBoxResult.No : MessageBoxResult.Cancel;
        }
    }
}
