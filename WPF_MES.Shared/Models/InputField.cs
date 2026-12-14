namespace WPF_MES.Shared.Models;

/// <summary>
/// 通用输入对话框字段。
/// </summary>
public class InputField
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Placeholder { get; set; } = string.Empty;
    public bool IsReadOnly { get; set; }

    public InputField() { }

    public InputField(string key, string label, string defaultValue = "")
    {
        Key = key;
        Label = label;
        Value = defaultValue;
    }

    public InputField(string key, string label, string defaultValue, string placeholder)
        : this(key, label, defaultValue)
    {
        Placeholder = placeholder;
    }
}
