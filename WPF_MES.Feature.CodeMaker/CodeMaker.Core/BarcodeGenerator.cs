using CodeMaker.Core.Models;
using ZXing;
using ZXing.Common;
using ZXing.QrCode.Internal;

namespace CodeMaker.Core;

/// <summary>
/// 基于 ZXing.NET 的条码生成服务，可直接被 WinForms / 控制台 / Web 等程序引用。
/// </summary>
public sealed class BarcodeGenerator
{
    public RasterImage Generate(string content, BarcodeOptions? options = null)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("条码内容不能为空。", nameof(content));

        options ??= new BarcodeOptions();
        var encodingOptions = CreateEncodingOptions(options);

        var writer = new BarcodeWriterPixelData
        {
            Format = ToZxingFormat(options.Kind),
            Options = encodingOptions
        };

        try
        {
            var pixelData = writer.Write(content);
            return new RasterImage(pixelData.Pixels, pixelData.Width, pixelData.Height);
        }
        catch (Exception ex) when (ex is not ArgumentException)
        {
            throw new InvalidOperationException($"生成 {options.Kind} 条码失败：{ex.Message}", ex);
        }
    }

    private static EncodingOptions CreateEncodingOptions(BarcodeOptions options)
    {
        var encodingOptions = new EncodingOptions
        {
            Width = Math.Max(32, options.Width),
            Height = Math.Max(32, options.Height),
            Margin = Math.Max(0, options.Margin),
            PureBarcode = true,
            NoPadding = false
        };

        encodingOptions.Hints[EncodeHintType.CHARACTER_SET] = "UTF-8";
        if (options.Kind == BarcodeKind.QrCode)
        {
            encodingOptions.Hints[EncodeHintType.ERROR_CORRECTION] = ToZxingLevel(options.ErrorCorrection);
            var size = Math.Max(64, Math.Min(options.Width, options.Height));
            encodingOptions.Width = size;
            encodingOptions.Height = size;
        }

        return encodingOptions;
    }

    private static BarcodeFormat ToZxingFormat(BarcodeKind kind) => kind switch
    {
        BarcodeKind.QrCode => BarcodeFormat.QR_CODE,
        BarcodeKind.Code128 => BarcodeFormat.CODE_128,
        BarcodeKind.Code39 => BarcodeFormat.CODE_39,
        BarcodeKind.Ean13 => BarcodeFormat.EAN_13,
        BarcodeKind.Ean8 => BarcodeFormat.EAN_8,
        BarcodeKind.Itf => BarcodeFormat.ITF,
        BarcodeKind.Code93 => BarcodeFormat.CODE_93,
        BarcodeKind.Pdf417 => BarcodeFormat.PDF_417,
        BarcodeKind.DataMatrix => BarcodeFormat.DATA_MATRIX,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "不支持的条码类型。")
    };

    private static ErrorCorrectionLevel ToZxingLevel(QrErrorCorrection level) => level switch
    {
        QrErrorCorrection.Low => ErrorCorrectionLevel.L,
        QrErrorCorrection.Medium => ErrorCorrectionLevel.M,
        QrErrorCorrection.Quartile => ErrorCorrectionLevel.Q,
        QrErrorCorrection.High => ErrorCorrectionLevel.H,
        _ => ErrorCorrectionLevel.M
    };
}
