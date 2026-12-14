using System.Collections.ObjectModel;
using System.Windows;
using WPF_MES.Shared.Models;

namespace WPF_MES.Shared.Views;

/// <summary>
/// 通用单/多字段输入对话框。
/// </summary>
public partial class InputDialog : Window
{
    public string DialogTitle { get; set; } = "输入";
    public string DialogPrompt { get; set; } = string.Empty;
    public ObservableCollection<InputField> Fields { get; }
    public Visibility PromptVisibility =>
        string.IsNullOrEmpty(DialogPrompt) ? Visibility.Collapsed : Visibility.Visible;

    public InputDialog(string title, string dialogPrompt, IEnumerable<InputField> fields)
    {
        InitializeComponent();
        DialogTitle = title;
        DialogPrompt = dialogPrompt;
        Fields = new ObservableCollection<InputField>(fields);
        DataContext = this;
        Loaded += OnLoaded;
    }

    public InputDialog(string title, IEnumerable<InputField> fields)
        : this(title, string.Empty, fields) { }

    public InputDialog(string title, params InputField[] fields)
        : this(title, string.Empty, fields) { }

    public InputDialog(string title, string label, string defaultValue = "")
        : this(title, string.Empty, new[] { new InputField("value", label, defaultValue) }) { }

    public Dictionary<string, string> GetValues()
        => Fields.ToDictionary(f => f.Key, f => f.Value);

    public string GetValue(string key)
        => Fields.FirstOrDefault(f => f.Key == key)?.Value ?? string.Empty;

    public List<string> GetValueList()
        => Fields.Select(f => f.Value).ToList();

    public bool AllNonEmpty()
        => Fields.All(f => !string.IsNullOrWhiteSpace(f.Value));

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var textBox = FindFirstTextBox(this);
        if (textBox is not null)
        {
            textBox.Focus();
            textBox.SelectAll();
        }
    }

    private static System.Windows.Controls.TextBox? FindFirstTextBox(DependencyObject parent)
    {
        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is System.Windows.Controls.TextBox textBox) return textBox;
            var found = FindFirstTextBox(child);
            if (found is not null) return found;
        }
        return null;
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
