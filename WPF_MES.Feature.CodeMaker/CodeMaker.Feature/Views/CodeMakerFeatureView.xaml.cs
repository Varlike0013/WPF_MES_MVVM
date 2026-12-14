using System.Windows;
using System.Windows.Controls;
using CodeMaker.Data.Configuration;
using CodeMaker.Feature.ViewModels;

namespace CodeMaker.Feature.Views;

/// <summary>
/// CodeMaker 插件主视图：ViewModel 与 UI 均由本插件提供，
/// 数据访问来自 CodeMaker.Data / CodeMaker.Core。
/// </summary>
public sealed partial class CodeMakerFeatureView : System.Windows.Controls.UserControl
{
    public MainViewModel Main { get; }
    public CsvImportViewModel Csv { get; }
    public DatabaseConfigViewModel Database { get; }
    public PreviewViewModel Preview { get; }

    public static readonly DependencyProperty SelectedTabProperty =
        DependencyProperty.Register(
            nameof(SelectedTab),
            typeof(int),
            typeof(CodeMakerFeatureView),
            new PropertyMetadata(0));

    public int SelectedTab
    {
        get => (int)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty, value);
    }

    public CodeMakerFeatureView()
    {
        Main = new MainViewModel(SettingsStore.Load());
        Csv = new CsvImportViewModel(Main, () => SelectedTab = 2);
        Database = new DatabaseConfigViewModel(Main, () => SelectedTab = 2);
        Preview = new PreviewViewModel(Main);

        DataContext = this;
        InitializeComponent();
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        => SyncPassword((PasswordBox)sender, OraclePasswordBox);

    private void OraclePasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        => SyncPassword((PasswordBox)sender, PasswordBox);

    private void SyncPassword(PasswordBox source, PasswordBox target)
    {
        Database.Password = source.Password;
        if (!string.Equals(target.Password, source.Password, StringComparison.Ordinal))
            target.Password = source.Password;
    }
}
