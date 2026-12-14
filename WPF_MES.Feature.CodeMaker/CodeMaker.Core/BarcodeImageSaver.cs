using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CodeMaker.Core.Models;

namespace CodeMaker.Core;

public enum BarcodeOutputFormat
{
    Png,
    Jpeg,
    Bmp
}

/// <summary>
/// 将条码像素与下方文本合成为一张图片并保存。
/// </summary>
public sealed class BarcodeImageSaver
{
    public RasterImage Compose(RasterImage barcode, string? displayText, BarcodeOptions options)
    {
        ArgumentNullException.ThrowIfNull(barcode);
        options ??= new BarcodeOptions();

        var text = options.ShowText ? displayText ?? string.Empty : string.Empty;
        var lines = string.IsNullOrWhiteSpace(text)
            ? Array.Empty<string>()
            : WrapText(text, options.FontFamily, options.FontSize, Math.Max(8, options.MaxCharsPerLine), barcode.Width);

        var lineHeight = (int)Math.Ceiling(options.FontSize * 1.45);
        var textHeight = lines.Length == 0 ? 0 : lineHeight * lines.Length + 16;
        var totalWidth = barcode.Width;
        var totalHeight = barcode.Height + textHeight;
        var backColor = ParseColor(options.BackColor, Color.White);
        var pixels = CreateFilledPixels(totalWidth, totalHeight, backColor);
        Buffer.BlockCopy(barcode.Pixels, 0, pixels, 0, barcode.Pixels.Length);

        var image = new RasterImage(pixels, totalWidth, totalHeight);
        if (lines.Length == 0)
            return image;

        using var bitmap = ToBitmap(image);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.HighQuality;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var font = CreateFont(options.FontFamily, options.FontSize);
        using var brush = new SolidBrush(ParseColor(options.ForeColor, Color.Black));
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        for (var i = 0; i < lines.Length; i++)
        {
            var box = new RectangleF(4, barcode.Height + 8 + i * lineHeight, totalWidth - 8, lineHeight);
            graphics.DrawString(lines[i], font, brush, box, format);
        }

        return FromBitmap(bitmap);
    }

    public void Save(RasterImage image, string filePath, BarcodeOutputFormat format = BarcodeOutputFormat.Png)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("文件路径不能为空。", nameof(filePath));

        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        using var bitmap = ToBitmap(image);
        var imageFormat = format switch
        {
            BarcodeOutputFormat.Jpeg => ImageFormat.Jpeg,
            BarcodeOutputFormat.Bmp => ImageFormat.Bmp,
            _ => ImageFormat.Png
        };
        bitmap.Save(filePath, imageFormat);
    }

    public byte[] ToBytes(RasterImage image, BarcodeOutputFormat format = BarcodeOutputFormat.Png)
    {
        using var stream = new MemoryStream();
        using (var bitmap = ToBitmap(image))
        {
            bitmap.Save(stream, format switch
            {
                BarcodeOutputFormat.Jpeg => ImageFormat.Jpeg,
                BarcodeOutputFormat.Bmp => ImageFormat.Bmp,
                _ => ImageFormat.Png
            });
        }
        return stream.ToArray();
    }

    internal static Bitmap ToBitmap(RasterImage image)
    {
        var bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            Marshal.Copy(image.Pixels, 0, data.Scan0, image.Pixels.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return bitmap;
    }

    private static RasterImage FromBitmap(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new byte[data.Stride * bitmap.Height];
        try
        {
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        if (data.Stride != bitmap.Width * 4)
        {
            var compact = new byte[bitmap.Width * bitmap.Height * 4];
            for (var y = 0; y < bitmap.Height; y++)
                Buffer.BlockCopy(pixels, y * data.Stride, compact, y * bitmap.Width * 4, bitmap.Width * 4);
            pixels = compact;
        }

        return new RasterImage(pixels, bitmap.Width, bitmap.Height);
    }

    private static byte[] CreateFilledPixels(int width, int height, Color color)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = color.B;
            pixels[i + 1] = color.G;
            pixels[i + 2] = color.R;
            pixels[i + 3] = 255;
        }
        return pixels;
    }

    private static string[] WrapText(string text, string fontFamily, int fontSize, int maxChars, int imageWidth)
    {
        using var measureBitmap = new Bitmap(1, 1);
        using var graphics = Graphics.FromImage(measureBitmap);
        using var font = CreateFont(fontFamily, fontSize);
        var maxWidth = Math.Max(60, imageWidth - 16);

        var lines = new List<string>();
        var current = string.Empty;
        foreach (var ch in text)
        {
            if (ch == '\n' || ch == '\r')
            {
                if (current.Length > 0) { lines.Add(current); current = string.Empty; }
                continue;
            }

            var candidate = current + ch;
            if (current.Length > 0 &&
                (current.Length >= maxChars || graphics.MeasureString(candidate, font).Width > maxWidth))
            {
                lines.Add(current);
                current = ch.ToString();
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0) lines.Add(current);
        return lines.Take(3).ToArray();
    }

    private static Font CreateFont(string family, int size)
    {
        var sizeF = Math.Max(8, Math.Min(120, size));
        try
        {
            return new Font(family, sizeF, FontStyle.Regular, GraphicsUnit.Pixel);
        }
        catch (ArgumentException)
        {
            return new Font(FontFamily.GenericSansSerif, sizeF, FontStyle.Regular, GraphicsUnit.Pixel);
        }
    }

    private static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            return ColorTranslator.FromHtml(hex.StartsWith('#') ? hex : "#" + hex);
        }
        catch (Exception)
        {
            return fallback;
        }
    }
}
