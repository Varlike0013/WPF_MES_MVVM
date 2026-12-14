using System.Windows;

namespace WPF_MES.Shared.Themes;

/// <summary>
/// 统一主题资源入口：把 WPF_MES.Shared/Themes/SharedStyles.xaml 合并到 Application.Resources。
/// </summary>
public static class SharedThemeResources
{
    public const string SharedStylesUri =
        "pack://application:,,,/WPF_MES.Shared;component/Themes/SharedStyles.xaml";

    public static ResourceDictionary Load()
        => new() { Source = new Uri(SharedStylesUri, UriKind.Absolute) };

    public static bool ApplyToApplication()
    {
        if (Application.Current is null) return false;
        return ApplyTo(Application.Current.Resources);
    }

    public static bool ApplyTo(ResourceDictionary target)
    {
        if (target.MergedDictionaries.Any(d =>
                string.Equals(d.Source?.OriginalString, SharedStylesUri, StringComparison.OrdinalIgnoreCase)))
            return false;

        target.MergedDictionaries.Add(Load());
        return true;
    }
}
