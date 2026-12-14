namespace CodeMaker.Core.Models;

/// <summary>
/// 一条待生成条码的数据。Value 用于编码，DisplayText 用于显示在条码下方。
/// </summary>
public sealed class BarcodeItem
{
    public BarcodeItem(string value, string? displayText = null, IReadOnlyDictionary<string, string>? fields = null)
    {
        Value = value ?? throw new ArgumentNullException(nameof(value));
        DisplayText = displayText ?? value;
        Fields = fields ?? new Dictionary<string, string>();
    }

    public string Value { get; }

    public string DisplayText { get; }

    public IReadOnlyDictionary<string, string> Fields { get; }

    public override string ToString() => DisplayText;
}
