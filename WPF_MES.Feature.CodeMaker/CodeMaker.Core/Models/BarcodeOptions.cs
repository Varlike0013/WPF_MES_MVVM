namespace CodeMaker.Core.Models;

/// <summary>
/// 条码生成与图片排版参数。颜色使用 #RRGGBB 格式，方便跨框架传递。
/// </summary>
public sealed class BarcodeOptions
{
    public BarcodeKind Kind { get; set; } = BarcodeKind.QrCode;

    public int Width { get; set; } = 420;

    public int Height { get; set; } = 240;

    public int Margin { get; set; } = 12;

    public QrErrorCorrection ErrorCorrection { get; set; } = QrErrorCorrection.Medium;

    public bool ShowText { get; set; } = true;

    public string FontFamily { get; set; } = "Microsoft YaHei";

    public int FontSize { get; set; } = 20;

    public int MaxCharsPerLine { get; set; } = 22;

    public string ForeColor { get; set; } = "#111111";

    public string BackColor { get; set; } = "#FFFFFF";

    public BarcodeOptions Clone() => (BarcodeOptions)MemberwiseClone();
}

public enum QrErrorCorrection
{
    Low,
    Medium,
    Quartile,
    High
}
